use std::{ffi::{c_char,CStr,CString},path::Path,ptr,panic::catch_unwind};
use polyg2p::{G2p,Lang};
// Callers supply valid NUL-terminated UTF-8 and serialize access per instance.
#[no_mangle]
pub unsafe extern "C" fn blue_g2p_open(dir:*const c_char)->*mut G2p {
    if dir.is_null(){return ptr::null_mut()}
    catch_unwind(std::panic::AssertUnwindSafe(||{
        let d=Path::new(CStr::from_ptr(dir).to_str().ok()?);
        if !d.join("de.lex").is_file(){return None}
        Some(Box::into_raw(Box::new(G2p::new(Some(d)))))
    })).ok().flatten().unwrap_or(ptr::null_mut())
}
#[no_mangle]
pub unsafe extern "C" fn blue_g2p_de(ctx:*const G2p,text:*const c_char)->*mut c_char {
    if ctx.is_null() || text.is_null(){return ptr::null_mut()}
    catch_unwind(std::panic::AssertUnwindSafe(||{
        let input=CStr::from_ptr(text).to_str().ok()?;
        CString::new((*ctx).phonemize(input,Lang::De)).ok().map(CString::into_raw)
    })).ok().flatten().unwrap_or(ptr::null_mut())
}
#[no_mangle]
pub unsafe extern "C" fn blue_g2p_free(p:*mut c_char){if !p.is_null(){drop(CString::from_raw(p))}}
#[no_mangle]
pub unsafe extern "C" fn blue_g2p_close(p:*mut G2p){if !p.is_null(){drop(Box::from_raw(p))}}

