#pragma once
#include <cstring>
#if defined(_MSC_VER) && _MSC_VER <= 1944
extern "C" size_t __stdcall __std_find_first_not_of_trivial_pos_1(const void* data,size_t n,const void* set,size_t m) noexcept {
    if(!m && n)return 0;
    for(size_t i=0;i<n;++i)if(!std::memchr(set,static_cast<const unsigned char*>(data)[i],m))return i;
    return std::string::npos;
}
extern "C" size_t __stdcall __std_find_last_not_of_trivial_pos_1(const void* data,size_t n,const void* set,size_t m) noexcept {
    if(!m && n)return n-1;
    while(n>0){
        --n;
        if(!std::memchr(set,static_cast<const unsigned char*>(data)[n],m))return n;
    }
    return std::string::npos;
}
#endif
