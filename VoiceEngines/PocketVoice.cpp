#include "PocketRuntime.h"
int main() {
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    try {
        PocketRuntime runtime(std::filesystem::current_path());
        return serve([&](Request r,const string& text){return runtime.generate(r,text);});
    } catch(const std::exception& e){std::cerr<<e.what();return 10;}
}
