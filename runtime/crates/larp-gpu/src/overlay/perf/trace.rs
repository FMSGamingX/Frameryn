//! Optional title-frame capture. Only the writer touches the filesystem.
//! A sequence gap invalidates a trace instead of turning writer stalls into fake hitches.

use std::io::{self, Write};
use std::sync::OnceLock;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::mpsc::{Receiver, SyncSender, sync_channel};

struct Sample {
    seq: u64,
    us: u32,
    presents: u64,
}

fn write_trace(file: impl Write, rx: Receiver<Sample>) -> io::Result<()> {
    let mut out = io::BufWriter::new(file);
    writeln!(out, "TitleFrame,FrameUs,PresentCount")?;
    for s in rx {
        writeln!(out, "{},{},{}", s.seq, s.us, s.presents)?;
        if s.seq.is_multiple_of(16) {
            out.flush()?;
        }
    }
    out.flush()
}

fn start() -> Option<SyncSender<Sample>> {
    let path = std::path::PathBuf::from(std::env::var_os("FRAMERYN_TRACE")?);
    let (tx, rx) = sync_channel(1024);
    let result = std::thread::Builder::new().name("frame-capture".into()).spawn(move || {
        let open = || -> io::Result<_> {
            larp_core::policy::ensure_outside_repo(&path).map_err(io::Error::other)?;
            std::fs::File::create_new(path)
        };
        if let Err(error) = open().and_then(|f| write_trace(f, rx)) {
            tracing::warn!("frame capture: could not write the trace ({error}), check the output folder");
        }
    });
    if let Err(error) = result {
        tracing::warn!("frame capture: could not start the writer ({error})");
        return None;
    }
    Some(tx)
}

pub(crate) fn record(us: u32) {
    static TX: OnceLock<Option<SyncSender<Sample>>> = OnceLock::new();
    static SEQ: AtomicU64 = AtomicU64::new(0);
    if let Some(tx) = TX.get_or_init(start) {
        let sample = Sample {
            seq: SEQ.fetch_add(1, Ordering::Relaxed) + 1,
            us,
            presents: super::PRESENTS.load(Ordering::Relaxed),
        };
        if tx.try_send(sample).is_err() {
            static WARN: std::sync::Once = std::sync::Once::new();
            WARN.call_once(|| tracing::warn!("frame capture: dropped a sample, discard this run (said once)"));
        }
    }
}

#[cfg(test)]
#[test]
fn title_intervals_do_not_include_generated_presents_as_frames() {
    let (tx, rx) = sync_channel(2);
    for seq in [1, 2] {
        tx.send(Sample { seq, us: 16_667, presents: 3 * seq }).unwrap();
    }
    drop(tx);
    let mut data = Vec::new();
    write_trace(&mut data, rx).unwrap();
    assert_eq!(data, b"TitleFrame,FrameUs,PresentCount\n1,16667,3\n2,16667,6\n");
}
