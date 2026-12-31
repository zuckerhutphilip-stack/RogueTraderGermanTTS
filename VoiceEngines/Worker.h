#pragma once
#include <windows.h>
#include <fcntl.h>
#include <io.h>
#include <cstdint>
#include <iostream>
#include <cmath>
#include <vector>
#include <string>
#include <stdexcept>
struct Audio {
    int rate;
    std::vector<float> pcm;
};
struct Request {
    int speaker, emotion;
    float speed;
    int length;
};
static_assert(sizeof(Request)==16);
template<class Generate> int serve(Generate generate) {
    _setmode(_fileno(stdin), _O_BINARY);
    _setmode(_fileno(stdout), _O_BINARY);
    Request r;
    while (std::cin.read(reinterpret_cast<char*>(&r), sizeof r)) {
        if (r.length<=0 || r.length>4096 || !(r.speed>=.6f && r.speed<=1.5f)) return 2;
        std::string text(r.length,0);
        if (!std::cin.read(text.data(),r.length)) return 3;
        Audio a = generate(r,text);
        if (a.pcm.empty() || a.pcm.size()>48000*90 || a.rate<8000 || a.rate>48000) return 4;
        for(float x:a.pcm) if (!std::isfinite(x)) return 5;
        int header[]={a.rate,static_cast<int>(a.pcm.size())};
        std::cout.write(reinterpret_cast<char*>(header),sizeof header);
        std::cout.write(reinterpret_cast<char*>(a.pcm.data()),a.pcm.size()*sizeof(float)).flush();
        if (!std::cout) return 6;
    }
    return 0;
}
