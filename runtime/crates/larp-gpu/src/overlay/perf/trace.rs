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

enum Message {
    Frame(Sample),
    Flush(SyncSender<()>),
}

static TX: OnceLock<Option<SyncSender<Message>>> = OnceLock::new();

fn write_trace(file: impl Write, rx: Receiver<Message>) -> io::Result<()> {
    let mut out = io::BufWriter::new(file);
    writeln!(out, "TitleFrame,FrameUs,PresentCount")?;
    for message in rx {
        match message {
            Message::Frame(s) => {
                writeln!(out, "{},{},{}", s.seq, s.us, s.presents)?;
                if s.seq.is_multiple_of(16) {
                    out.flush()?;
                }
            }
            Message::Flush(done) => {
                out.flush()?;
                let _ = done.try_send(());
            }
        }
    }
    out.flush()
}

fn start() -> Option<SyncSender<Message>> {
    let path = std::path::PathBuf::from(std::env::var_os("FRAMERYN_TRACE")?);
    let (tx, rx) = sync_channel(1024);
    let result = std::thread::Builder::new()
        .name("frame-capture".into())
        .spawn(move || {
            let open = || -> io::Result<_> {
                larp_core::policy::ensure_outside_repo(&path).map_err(io::Error::other)?;
                std::fs::File::create_new(path)
            };
            if let Err(error) = open().and_then(|f| write_trace(f, rx)) {
                tracing::warn!(
                    "frame capture: could not write the trace ({error}), check the output folder"
                );
            }
        });
    if let Err(error) = result {
        tracing::warn!("frame capture: could not start the writer ({error})");
        return None;
    }
    Some(tx)
}

pub(crate) fn record(us: u32) {
    static SEQ: AtomicU64 = AtomicU64::new(0);
    if let Some(tx) = TX.get_or_init(start) {
        let sample = Sample {
            seq: SEQ.fetch_add(1, Ordering::Relaxed) + 1,
            us,
            presents: super::PRESENTS.load(Ordering::Relaxed),
        };
        if tx.try_send(Message::Frame(sample)).is_err() {
            static WARN: std::sync::Once = std::sync::Once::new();
            WARN.call_once(|| {
                tracing::warn!("frame capture: dropped a sample, discard this run (said once)")
            });
        }
    }
}

/// An orderly window close can terminate the process before main returns.
/// Only the shutdown thread waits, with no capture or graphics lock held.
pub fn flush_trace() {
    let Some(Some(tx)) = TX.get() else { return };
    let (done, ack) = sync_channel(1);
    if tx.try_send(Message::Flush(done)).is_err()
        || ack
            .recv_timeout(std::time::Duration::from_millis(250))
            .is_err()
    {
        tracing::warn!("frame capture: final write unconfirmed, discard this run");
    }
}

#[cfg(test)]
#[test]
fn title_intervals_do_not_include_generated_presents_as_frames() {
    let (tx, rx) = sync_channel(2);
    for seq in [1, 2] {
        tx.send(Message::Frame(Sample {
            seq,
            us: 16_667,
            presents: 3 * seq,
        }))
        .unwrap();
    }
    drop(tx);
    let mut data = Vec::new();
    write_trace(&mut data, rx).unwrap();
    assert_eq!(
        data,
        b"TitleFrame,FrameUs,PresentCount\n1,16667,3\n2,16667,6\n"
    );
}

#[cfg(test)]
#[test]
fn shutdown_acknowledges_only_a_successfully_flushed_tail() {
    struct Sink {
        fail: bool,
        bytes: Vec<u8>,
    }
    impl Write for Sink {
        fn write(&mut self, bytes: &[u8]) -> io::Result<usize> {
            self.bytes.write(bytes)
        }
        fn flush(&mut self) -> io::Result<()> {
            if self.fail {
                Err(io::Error::other("fixture"))
            } else {
                Ok(())
            }
        }
    }
    for fail in [true, false] {
        let mut sink = Sink {
            fail,
            bytes: Vec::new(),
        };
        let (tx, rx) = sync_channel(2);
        let (done, ack) = sync_channel(1);
        tx.send(Message::Frame(Sample {
            seq: 1,
            us: 10_000,
            presents: 2,
        }))
        .unwrap();
        tx.send(Message::Flush(done)).unwrap();
        drop(tx);
        assert_eq!(write_trace(&mut sink, rx).is_ok(), !fail);
        assert_eq!(ack.try_recv().is_ok(), !fail);
        assert!(sink.bytes.ends_with(b"1,10000,2\n"));
    }
}
