#include <torch/script.h>
#include <ATen/Parallel.h>
#include "Phonemes.h"
using namespace std;
struct Frontend {
    GermanIpa ipa;
    unordered_map<string,int> ids;
    Frontend(const wchar_t* directory=nullptr):ipa(directory){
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
int main(){
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    try{
        at::set_num_threads(2);
        torch::NoGradGuard guard;
        auto model=torch::jit::load("tiny6.pt");
        model.eval();
        Frontend front;
        return serve([&](Request r,const string& text){
            if(r.speaker<0 || r.speaker>73 || r.speaker==3 || r.emotion<0 || r.emotion>7)return Audio{};
            vector<int64_t> ids,stress;
            front.encode(text,ids,stress);
            if(ids.size()<3 || ids.size()>510)return Audio{};
            auto mono=model.forward({torch::tensor(ids).unsqueeze(0),torch::tensor(stress).unsqueeze(0),
                 torch::tensor({int64_t(r.speaker)},torch::kInt64),torch::tensor({int64_t(r.emotion)},torch::kInt64)}).toTensor().contiguous();
            const auto p=mono.data_ptr<float>();
            return Audio{24000,vector<float>(p,p+mono.numel())};
        });
    }catch(const exception& e){cerr<<e.what();return 10;}
}
