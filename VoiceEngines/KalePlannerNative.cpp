// Native Kale German frontend. Generated C is built with WABT at development time.
#include "phony.h"
#include "nrmlz.h"
#include "wasm-rt-exceptions.h"
#include "wasm-rt-impl.h"
#include <algorithm>
#include <filesystem>
#include <fstream>
#include <memory>
#include <mutex>
#include <stdexcept>
#include <string>
#include <vector>
#include <cstring>
#include <cctype>
using namespace std;
namespace fs=std::filesystem;
struct w2c_0x2E0x2Fphony__wasm__bg0x2Ejs { w2c_phony* module; };
struct w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs { w2c_nrmlz* module; vector<unique_ptr<string>> strings; };
static int truth, falsity, error_marker;
static string readmem(wasm_rt_memory_t* m,u32 p,u32 n) {
    if(p>m->size || n>m->size-p)throw runtime_error("memory range");
    return string((char*)m->data+p,n);
}
static void initrefs(wasm_rt_externref_table_t* t) {
    if(t->size<1028){wasm_rt_trap(WASM_RT_TRAP_UNREACHABLE);return;}
    t->data[0]=nullptr;t->data[1024]=nullptr;t->data[1025]=nullptr;
    t->data[1026]=&truth;t->data[1027]=&falsity;
}
static void put32(wasm_rt_memory_t* m,u32 p,u32 v) {
    if(p>m->size || 4>m->size-p){wasm_rt_trap(WASM_RT_TRAP_OOB);return;}
    memcpy(m->data+p,&v,4);
}
wasm_rt_externref_t w2c_0x2E0x2Fphony__wasm__bg0x2Ejs_0x5F_wbg_Error_208446807d0d1e30(w2c_0x2E0x2Fphony__wasm__bg0x2Ejs*,u32,u32){return &error_marker;}
void w2c_0x2E0x2Fphony__wasm__bg0x2Ejs_0x5F_wbg_0x5F_wbindgen_throw_4c88d8bf264fd984(w2c_0x2E0x2Fphony__wasm__bg0x2Ejs*,u32,u32){wasm_rt_trap(WASM_RT_TRAP_UNREACHABLE);}
void w2c_0x2E0x2Fphony__wasm__bg0x2Ejs_0x5F_wbindgen_init_externref_table(w2c_0x2E0x2Fphony__wasm__bg0x2Ejs* h){initrefs(w2c_phony_0x5F_wbindgen_externrefs(h->module));}
wasm_rt_externref_t w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbg_Error_208446807d0d1e30(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs*,u32,u32){return &error_marker;}
u32 w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbg_0x5F_wbindgen_boolean_get_4f1baf9a00be3c74(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs*,wasm_rt_externref_t v){return v==&truth?1:v==&falsity?0:0xffffff;}
void w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbg_0x5F_wbindgen_string_get_7ce8eee7fd327545(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs* h,u32 dst,wasm_rt_externref_t v){
    u32 p=0,len=0;
    for(auto& s:h->strings)if(s.get()==v){
        len=(u32)s->size();p=w2c_nrmlz_0x5F_wbindgen_malloc(h->module,len,1);
        auto m=w2c_nrmlz_memory(h->module); if(p>m->size||len>m->size-p){wasm_rt_trap(WASM_RT_TRAP_OOB);return;}
        memcpy(m->data+p,s->data(),len);break;
    }
    auto m=w2c_nrmlz_memory(h->module);put32(m,dst,p);put32(m,dst+4,len);
}
void w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbg_0x5F_wbindgen_throw_4c88d8bf264fd984(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs*,u32,u32){wasm_rt_trap(WASM_RT_TRAP_UNREACHABLE);}
wasm_rt_externref_t w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbg_call_a410eb4b59ed5965(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs*,wasm_rt_externref_t,wasm_rt_externref_t,wasm_rt_externref_t){
    wasm_rt_trap(WASM_RT_TRAP_UNREACHABLE);return nullptr;
}
wasm_rt_externref_t w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbindgen_generic_0000000000000001(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs* h,u32 p,u32 len){
    h->strings.emplace_back(make_unique<string>(readmem(w2c_nrmlz_memory(h->module),p,len)));
    return h->strings.back().get();
}
void w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs_0x5F_wbindgen_init_externref_table(w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs* h){initrefs(w2c_nrmlz_0x5F_wbindgen_externrefs(h->module));}
template<class F,class... A> static auto guarded(F f,A... a)->decltype(f(a...)) {
    if(wasm_rt_impl_try()!=WASM_RT_TRAP_NONE)throw runtime_error("native frontend trap");
    return f(a...);
}
static string filetext(const fs::path& p) {
    ifstream f(p,ios::binary);if(!f)throw runtime_error("missing planner data");
    return string(istreambuf_iterator<char>(f),istreambuf_iterator<char>());
}
static mutex gate;
static void init_thread(){
    static bool initialized=[](){wasm_rt_init();return true;}();
    (void)initialized;
    thread_local bool thread_initialized=[](){wasm_rt_init_thread();return true;}();
    (void)thread_initialized;
}
struct Planner {
    w2c_phony p{}; w2c_nrmlz n{};
    w2c_0x2E0x2Fphony__wasm__bg0x2Ejs ph{&p};
    w2c_0x2E0x2Fnrmlz__wasm__bg0x2Ejs nh{&n,{}};
    bool pi=false,ni=false;u32 model=0;
    string vocab,result;
    u32 putp(const string& s){
        u32 a=guarded(w2c_phony_0x5F_wbindgen_malloc,&p,(u32)s.size(),1);
        auto m=guarded(w2c_phony_memory,&p);if(a>m->size||s.size()>m->size-a)throw runtime_error("memory");
        memcpy(m->data+a,s.data(),s.size());return a;
    }
    u32 putn(const string& s){
        u32 a=guarded(w2c_nrmlz_0x5F_wbindgen_malloc,&n,(u32)s.size(),1);
        auto m=guarded(w2c_nrmlz_memory,&n);if(a>m->size||s.size()>m->size-a)throw runtime_error("memory");
        memcpy(m->data+a,s.data(),s.size());return a;
    }
    void open(const fs::path& dir){
        string frontend=filetext(dir/"assets/frontend.json");
        string lex=filetext(dir/"assets/german.lex");
        string weights=filetext(dir/"assets/models.safetensors");
        vocab=filetext(dir/"vocabulary.json");
        guarded(wasm2c_phony_instantiate,&p,&ph);pi=true;
        guarded(w2c_phony_0x5F_wbindgen_start,&p);
        guarded(wasm2c_nrmlz_instantiate,&n,&nh);ni=true;
        guarded(w2c_nrmlz_0x5F_wbindgen_start,&n);guarded(w2c_nrmlz_warmUp,&n);
        auto a=putp(frontend),b=putp(lex);
        auto r=guarded(w2c_phony_phony_fromPacked,&p,a,(u32)frontend.size(),b,(u32)lex.size());
        if(r.i2 || !r.i0)throw runtime_error("phony data");model=r.i0;
        auto w=putp(weights);auto lr=guarded(w2c_phony_phony_loadModels,&p,model,w,(u32)weights.size());
        if(lr.i1)throw runtime_error("phony weights");
    }
    ~Planner(){
        try {
            if(model)guarded(w2c_phony_0x5F_wbg_phony_free,&p,model,0);
            if(ni)guarded(wasm2c_nrmlz_free,&n);
            if(pi)guarded(wasm2c_phony_free,&p);
        } catch(...) {}
    }
    string takep(wasm_multi_iiii r){
        if(r.i3)throw runtime_error("phony result");
        auto s=readmem(guarded(w2c_phony_memory,&p),r.i0,r.i1);
        guarded(w2c_phony_0x5F_wbindgen_free,&p,r.i0,r.i1,1);return s;
    }
    string normalize(const string& text){
        string lang="de";auto a=putn(lang),b=putn(text);
        auto r=guarded(w2c_nrmlz_normalize,&n,a,2,b,(u32)text.size());
        if(r.i3)throw runtime_error("normalize");
        auto s=readmem(guarded(w2c_nrmlz_memory,&n),r.i0,r.i1);
        guarded(w2c_nrmlz_0x5F_wbindgen_free,&n,r.i0,r.i1,1);nh.strings.clear();return s;
    }
    string plan(const string& text){
        auto norm=normalize(text);string lang="de",spans="[]";
        auto a=putp(norm),b=putp(lang),c=putp(spans);
        auto phones=takep(guarded(w2c_phony_phony_phonemize,&p,model,a,(u32)norm.size(),b,2,c,2));
        auto d=putp(phones);
        auto chunks=takep(guarded(w2c_phony_sentencePlan,&p,d,(u32)phones.size(),128));
        // Split a JSON array at top-level commas while respecting quoted strings.
        size_t pos=0;while(pos<chunks.size() && isspace((unsigned char)chunks[pos]))++pos;
        if(pos==chunks.size()||chunks[pos++]!='[')throw runtime_error("plan array");
        vector<u32> ids;size_t start=pos;int depth=0;bool quoted=false,escape=false,done=false;
        for(;pos<chunks.size();++pos){
            char ch=chunks[pos];
            if(quoted){if(escape)escape=false;else if(ch=='\\')escape=true;else if(ch=='"')quoted=false;continue;}
            if(ch=='"'){quoted=true;continue;}
            if(ch=='{'||ch=='['){++depth;continue;}
            if((ch=='}'||ch==']') && depth>0){--depth;continue;}
            if(depth==0 && (ch==','||ch==']')){
                auto part=chunks.substr(start,pos-start);
                auto first=part.find_first_not_of(" \t\r\n");
                if(first!=string::npos){
                    auto last=part.find_last_not_of(" \t\r\n");part=part.substr(first,last-first+1);
                    auto x=putp(part),y=putp(vocab);
                    auto r=guarded(w2c_phony_toKale,&p,x,(u32)part.size(),y,(u32)vocab.size());
                    if(r.i3)throw runtime_error("tokens");
                    auto mem=guarded(w2c_phony_memory,&p);u32 count=r.i1;
                    if(r.i0>mem->size || uint64_t(count)*4>mem->size-r.i0)throw runtime_error("tokens range");
                    vector<u32> next(count);memcpy(next.data(),mem->data+r.i0,count*4);
                    guarded(w2c_phony_0x5F_wbindgen_free,&p,r.i0,count*4,4);
                    if(next.size()<2||next.front()!=0||next.back()!=0)throw runtime_error("token boundary");
                    if(!ids.empty()){ids.pop_back();ids.push_back(16);ids.insert(ids.end(),next.begin()+1,next.end());}
                    else ids=move(next);
                }
                if(ch==']'){done=true;break;}start=pos+1;
            }
        }
        if(!done||ids.size()<3||ids.size()>510)throw runtime_error("tokens length");
        string out;
        for(auto id:ids){if(id>177)throw runtime_error("token id");if(!out.empty())out+=',';out+=to_string(id);}
        return out;
    }
};
#define API extern "C" __declspec(dllexport)
API void* kp_open(const wchar_t* dir) noexcept {
    try{if(!dir)return nullptr;lock_guard<mutex> l(gate);init_thread();auto p=make_unique<Planner>();p->open(dir);return p.release();}
    catch(...){return nullptr;}
}
API void kp_close(void* ctx) noexcept {
    if(!ctx)return;
    try{lock_guard<mutex> l(gate);init_thread();delete static_cast<Planner*>(ctx);}catch(...){}
}
API const char* kp_plan(void* ctx,const char* text) noexcept {
    if(!ctx||!text||strlen(text)>4000)return nullptr;
    try{lock_guard<mutex> l(gate);init_thread();auto p=static_cast<Planner*>(ctx);p->result=p->plan(text);return p->result.c_str();}
    catch(...){return nullptr;}
}
