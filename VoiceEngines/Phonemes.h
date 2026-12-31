#pragma once
#include "Worker.h"
#include <sstream>
#include <filesystem>
#include <unordered_map>
class GermanIpa {
    HMODULE dll;
    template<class T> T load(const char* name) {
        auto fn=dll ? GetProcAddress(dll,name) : nullptr;
        if(!fn) throw std::runtime_error(name);
        return reinterpret_cast<T>(fn);
    }
    using Translate=const char*(*)(const void**,int,int);
    Translate translate;
public:
    GermanIpa(const wchar_t* directory=nullptr)
      : dll(directory ? LoadLibraryExW((std::filesystem::path(directory)/L"espeak-ng.dll").c_str(),nullptr,0x1100)
                      : LoadLibraryW(L"espeak-ng.dll"))
      , translate(nullptr) {
        translate=load<Translate>("espeak_TextToPhonemes");
        std::string data=".";
        if(directory) {
            int n=WideCharToMultiByte(CP_UTF8,0,directory,-1,nullptr,0,nullptr,nullptr);
            if(n<=0)throw std::runtime_error("espeak path");
            data.resize(n);
            WideCharToMultiByte(CP_UTF8,0,directory,-1,data.data(),n,nullptr,nullptr);
        }
        if(load<int(*)(int,int,const char*,int)>("espeak_Initialize")(2,0,data.c_str(),0x8000)<=0 ||
           load<int(*)(const char*)>("espeak_SetVoiceByName")("de")!=0)
            throw std::runtime_error("espeak de");
    }
private:
    std::string readPlain(const std::string& text,int sep=0) {
        const void* p=text.c_str();
        std::string result;
        while(p && *static_cast<const char*>(p)){
            auto before=p;
            auto chunk=translate(&p,1,2+(sep<<8));
            if(!chunk || p==before) throw std::runtime_error("phonemes");
            if(!result.empty()) result+=" ";
            result+=chunk;
        }
        return result;
    }
public:
    std::string read(const std::string& text,int sep=0) {
        if(sep || text.find("{{")==std::string::npos)return readPlain(text,sep);
        std::string result;
        auto append=[&](const std::string& value,bool space){
            if(value.empty())return;
            if(space && !result.empty() && result.back()!=' ')result+=' ';
            result+=value;
        };
        for(size_t pos=0;pos<text.size();){
            auto open=text.find("{{",pos);
            auto end=open==std::string::npos?text.size():open;
            if(end>pos){
                auto plain=text.substr(pos,end-pos);
                auto sound=readPlain(plain,0);
                append(sound,plain.front()==' ' || (pos>0 && text[pos-1]==' '));
            }
            if(open==std::string::npos)break;
            auto close=text.find("}}",open+2);
            if(close==std::string::npos)throw std::runtime_error("IPA marker");
            append(text.substr(open+2,close-open-2),open>0 && text[open-1]==' ');
            pos=close+2;
        }
        return result;
    }
};
