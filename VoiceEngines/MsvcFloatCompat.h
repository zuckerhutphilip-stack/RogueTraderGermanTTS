#pragma once
#if defined(_MSC_VER) && _MSC_VER <= 1944
// The v0.8.61 static library references newer MSVC float range helpers.
template<bool Min> static const void* extreme(const void* a,const void* b) noexcept {
    auto best=static_cast<const float*>(a);
    for(auto p=best;p!=b;++p)if(Min ? *p<*best : *p>*best)best=p;
    return best;
}
extern "C" const void* __stdcall __std_min_element_f_(const void* a,const void* b) noexcept {return extreme<true>(a,b);}
extern "C" const void* __stdcall __std_max_element_f_(const void* a,const void* b) noexcept {return extreme<false>(a,b);}
#endif
