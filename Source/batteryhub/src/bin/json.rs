//! `batteryhub-json`: one read of every supported device, printed as a JSON array on stdout, then
//! exit. No window, tray, settings changes, updater or network, so other apps and scripts can run
//! it on a schedule (Pitwall, github.com/igoredm/pitwall, runs it every minute for its widget).
//!
//! The fields match the C++ BatteryHub's `--json` (src/json_output.h) so existing readers keep
//! working; adding a field is backwards compatible.
#![cfg(windows)]

use std::io::Write;

use batteryhub::{DeviceKind, DeviceStatus};

fn escape(s: &str) -> String {
    let mut o = String::with_capacity(s.len() + 8);
    for c in s.chars() {
        match c {
            '"' => o.push_str("\\\""),
            '\\' => o.push_str("\\\\"),
            '\n' => o.push_str("\\n"),
            '\r' => o.push_str("\\r"),
            '\t' => o.push_str("\\t"),
            c if (c as u32) < 0x20 => o.push_str(&format!("\\u{:04x}", c as u32)),
            c => o.push(c),
        }
    }
    o
}

fn kind(k: DeviceKind) -> &'static str {
    match k {
        DeviceKind::Mouse => "mouse",
        DeviceKind::Headset => "headset",
        DeviceKind::Earbuds => "buds",
        DeviceKind::Microphone => "microphone",
        DeviceKind::Speaker => "speaker",
        DeviceKind::Keyboard => "keyboard",
        DeviceKind::Gamepad => "gamepad",
        DeviceKind::Phone => "phone",
        // Microphone, Speaker and anything added later: Pitwall guesses the kind from the name
        _ => "other",
    }
}

fn to_json(list: &[DeviceStatus]) -> String {
    let items: Vec<String> = list
        .iter()
        .map(|s| {
            let detail = if s.detail.is_empty() { s.buds.and_then(|b| b.levels()).unwrap_or_default() } else { s.detail.clone() };
            let measured_at = s.measured_at.map(|at| at.to_string());
            format!(
                "{{\"key\":\"{}\",\"name\":\"{}\",\"via\":\"{}\",\"kind\":\"{}\",\"percent\":{},\"level\":\"{}\",\"detail\":\"{}\",\"charging\":{},\"full\":{},\"asleep\":{},\"connected\":{},\"millivolts\":{},\"graceSec\":{},{}\"measuredAt\":{}}}",
                escape(&s.key),
                escape(&s.name),
                escape(&s.via),
                kind(s.kind),
                s.percent,
                escape(&s.level_text),
                escape(&detail),
                s.charging,
                s.full,
                s.asleep,
                s.connected,
                s.millivolts,
                s.grace_sec,volt_fields(s),
                measured_at.as_deref().unwrap_or("null")
            )
        })
        .collect();
    format!("[{}]\n", items.join(","))
}

fn main() {
    // English texts ("2.4 GHz receiver", "Low"...) whatever the Windows language: Pitwall translates.
    batteryhub::i18n::set_language("en");
    let args:Vec<_>=std::env::args().collect();
    if args.get(1).map(String::as_str)==Some("--signal") {
        let values = batteryhub::device::in_mta(|| {
        let mut values = Vec::new();
        if batteryhub::ble::ensure_watcher() {
            std::thread::sleep(std::time::Duration::from_millis(1050));
            for id in args.iter().skip(2).take(24) {
                if let Ok(addr) = u64::from_str_radix(id,16) {
                    if let Some(db) = batteryhub::ble::signal(addr) {
                        values.push(format!("{{\"key\":\"DEV_{addr:012X}\",\"slot\":{db}}}"));
                    }
                }
            }
        }
        values
        });
        println!("[{}]",values.join(","));
        return;
    }
    let mut rows=batteryhub::poll_all_devices();
    if args.len()>1{
        if adjust(&rows,&args).is_none(){std::process::exit(2);}
        rows=batteryhub::poll_all_devices();
    }
    let text=to_json(&rows);
    let mut out = std::io::stdout().lock();
    let _ = out.write_all(text.as_bytes());
    let _ = out.flush();
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn escapes() {
        assert_eq!(escape("a\"b\\c\nd\u{1}"), "a\\\"b\\\\c\\nd\\u0001");
        assert_eq!(escape("Fone ção"), "Fone ção");
    }

    #[test]
    fn array() {
        let s = DeviceStatus { key: "k".into(), name: "AULA X5 Ultra".into(), kind: DeviceKind::Mouse, percent: 77, ..Default::default() };
        let j = to_json(&[s]);
        assert!(j.starts_with("[{\"key\":\"k\",\"name\":\"AULA X5 Ultra\",\"via\":\"\",\"kind\":\"mouse\",\"percent\":77,"));
        assert!(j.ends_with("}]\n"));
        assert_eq!(to_json(&[]), "[]\n");
    }

    #[test]
    fn measurement_time_is_numeric_or_null() {
        let cached = DeviceStatus { percent: 77, asleep: true, measured_at: Some(1_700_000_000), ..Default::default() };
        let untimed = DeviceStatus { percent: 77, ..Default::default() };
        assert!(to_json(&[cached]).contains("\"measuredAt\":1700000000}"));
        assert!(to_json(&[untimed]).contains("\"measuredAt\":null}"));
    }
}

// Volt 7.2, 2026-12-13. Changes under GPL-3.0-or-later.
// Ordinary invocations remain read-only. Explicit writes must match a fresh snapshot.
fn fingerprint(s:&DeviceStatus)->String {
    let Some(d)=&s.dpi else{return String::new()};
    let bytes=format!("{}|{}|{}|{:?}",s.key,s.name,d.active,d.stages);
    bytes.bytes().map(|v|format!("{v:02x}")).collect()
}
fn volt_fields(s:&DeviceStatus)->String {
    if !s.connected || s.asleep || s.kind!=DeviceKind::Mouse {return String::new()}
    let Some(d)=&s.dpi else{return String::new()};
    if d.active>=d.stages.len() || d.stages.len()>8{return String::new()}
    let driver=if s.key.starts_with("razer:"){"razer"}else if s.vid==0x046d{"logi"}else{return String::new()};
    let values:Vec<u16>=d.stages.iter().map(|x|x.1).collect();
    format!("\"driver\":\"{}\",\"tag\":\"{}\",\"slot\":{},\"dpi\":{:?},",driver,fingerprint(s),d.active,values)
}
fn adjust(rows:&[DeviceStatus],args:&[String])->Option<()> {
    if args.len()!=5 || args[1]!="--volt-dpi"{return None}
    let mut candidates=rows.iter().filter(|s|!volt_fields(s).is_empty()&&fingerprint(s)==args[2]);
    let s=candidates.next()?;
    if candidates.next().is_some(){return None}
    let d=s.dpi.as_ref()?;
    let i=args[3].parse::<usize>().ok()?;
    let v=args[4].parse::<u16>().ok()?;
    let old=d.stages.get(i)?.1;
    if s.vid==0x046d{
        batteryhub::drivers::logitech::set_dpi(&s.key,v)?;
    }else{
        let pid=u16::from_str_radix(s.key.strip_prefix("razer:")?,16).ok()?;
        if old!=v{batteryhub::drivers::razer::set_dpi_value(0x1532,pid,i,v)?;}
        if d.active!=i{batteryhub::drivers::razer::set_dpi_stage(0x1532,pid,i)?;}
    }
    Some(())
}
