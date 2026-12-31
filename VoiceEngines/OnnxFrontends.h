#pragma once
#include <fstream>
#include <cstring>
#include "Phonemes.h"
using namespace std;
struct TinyFrontend {
    GermanIpa ipa;
    unordered_map<string,int> ids;
    TinyFrontend(const wchar_t* directory=nullptr):ipa(directory){
        ifstream file(directory ? std::filesystem::path(directory)/L"symbols.txt" : std::filesystem::path("symbols.txt"));
        string symbol; int id=0;
        while(file>>symbol) ids.emplace(symbol,id++);
        if(id<70 || ids.at("p")!=17) throw runtime_error("symbols.txt");
    }
    void encode(const string& text, vector<int64_t>& tokens, vector<int64_t>& stress) {
        auto emit=[&](int id,int level=0){tokens.push_back(id);stress.push_back(level);};
        emit(1);
        static const unordered_map<string,string> replacements={
            {"r","ʁ"},{"ɾ","ʁ"},{"ʀ","ʁ"},{"ɹ","ʁ"},{"ɑː","aː"},{"ɑ","a"},{"æ","ɛ"},
            {"ʌ","a"},{"ɒ","ɔ"},{"ɜ","ɐ"},{"ɜː","øː"},{"ɚ","ɐ"},{"ɔø","ɔɪ"},{"ɔʏ","ɔɪ"},
            {"eɪ","eː"},{"oʊ","oː"},{"ɔː","oː"},{"θ","s"},{"ð","z"},{"χ","x"}};
        for(size_t start=0;start<text.size();){
            auto end=text.find_first_of(",.?!;:",start);
            if(end==string::npos) end=text.size();
            if(end>start){
                istringstream words(ipa.read(text.substr(start,end-start),'_'));
                string word;
                while(words>>word){
                    istringstream parts(word); string phone;
                    bool first=true;
                    while(getline(parts,phone,'_')){
                        if(phone.empty() || phone.front()=='(')continue;
                        int level=0;
                        for(auto mark:{"ˈ","ˌ"}){
                            auto pos=phone.find(mark);
                            if(pos!=string::npos){level=string(mark)=="ˈ"?1:2;phone.erase(pos,strlen(mark));}
                        }
                        if(phone.empty())continue;
                        if(first && (tokens.back()>=17 || tokens.back()==4))emit(3);
                        first=false;
                        if(replacements.count(phone))phone=replacements.at(phone);
                        if(phone=="n̩"||phone=="l̩"||phone=="m̩"){emit(ids.at("ə"),level);phone.resize(1);level=0;}
                        emit(ids.count(phone)?ids.at(phone):4,level);
                    }
                }
            }
            if(end<text.size())emit(ids.at(text.substr(end,1)));
            start=end+1;
        }
        emit(2);
    }
};

struct KaleFrontend {
 GermanIpa ipa;
 unordered_map<string,int> vocab;
 KaleFrontend(const wchar_t* directory):ipa(directory) {
  ifstream file(filesystem::path(directory)/L"symbols.tsv");string line;
  while(getline(file,line)){auto tab=line.find('\t');vocab.emplace(line.substr(0,tab),stoi(line.substr(tab+1)));}
  vocab["ɔø"]=vocab.at("ɔɪ");
 }
 vector<int64_t> encode(const string& text) {
            vector<int64_t> ids;
            if(text.rfind("#ids:",0)==0) {
                istringstream tokens(text.substr(5)); string token;
                while(getline(tokens,token,',')) {
                    if(token.empty() || token.size()>3 || token.find_first_not_of("0123456789")!=string::npos)return {};
                    int id=stoi(token);
                    if(id<0 || id>177 || ids.size()>=510)return {};
                    ids.push_back(id);
                }
                if(ids.size()<3 || ids.front()!=0 || ids.back()!=0)return {};
            } else {
            ids.push_back(0);
            for(size_t start=0;start<text.size();){
                auto end=text.find_first_of(",.?!;:",start);
                if(end==string::npos)end=text.size();
                if(end>start){
                    istringstream words(ipa.read(text.substr(start,end-start),'_'));
                    string word;
                    while(words>>word){
                        if(ids.size()>1)ids.push_back(16);
                        istringstream parts(word);string unit;
                        while(getline(parts,unit,'_')){
                            if(unit.empty())continue;
                            if(unit.find("ˈ")==0||unit.find("ˌ")==0){
                                ids.push_back(vocab.at(unit.substr(0,2))); unit.erase(0,2);
                            }
                            if(vocab.count(unit))ids.push_back(vocab.at(unit));
                            else if(unit=="r")ids.push_back(vocab.at("ʁ"));
                            else
                            {
                                // eSpeak sometimes returns a vowel and length mark
                                // as one unit. Preserve both when the vocabulary
                                // contains their individual symbols.
                                vector<int> fallback;
                                for(size_t i=0;i<unit.size();)
                                {
                                    size_t j=i+1;
                                    while(j<unit.size() && (unit[j]&0xc0)==0x80)++j;
                                    auto part=unit.substr(i,j-i);
                                    if(part=="r")part="ʁ";
                                    if(vocab.count(part))fallback.push_back(vocab.at(part));
                                    i=j;
                                }
                                ids.insert(ids.end(),fallback.begin(),fallback.end());
                            }
                        }
                    }
                }
                if(end<text.size())ids.push_back(vocab.at(text.substr(end,1)));
                start=end+1;
            }
            if(ids.size()<2||ids.size()>510)return {};
            ids.push_back(0);
            }

 return ids;
 }
};
