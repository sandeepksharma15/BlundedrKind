use chasolver::{is_unwinnable_fast, winnability, Winnability};
use chess::{Board, Color};
use std::ffi::{c_char, CStr};
use std::panic::catch_unwind;

#[no_mangle]
pub unsafe extern "C" fn blunderkind_is_unwinnable(fen: *const c_char, color: i32) -> i32 {
    if fen.is_null() {
        return 0;
    }

    // A rejected position, search limit, or panic must never award a draw.
    catch_unwind(|| {
        let fen = unsafe { CStr::from_ptr(fen) }.to_str().ok()?;
        let board: Board = fen.parse().ok()?;
        let winner = match color {
            0 => Color::White,
            1 => Color::Black,
            _ => return None,
        };

        let impossible = is_unwinnable_fast(&board, winner)
            || matches!(winnability(&board, winner), Some(Winnability::Unwinnable));
        Some(i32::from(impossible))
    })
    .ok()
    .flatten()
    .unwrap_or(0)
}
