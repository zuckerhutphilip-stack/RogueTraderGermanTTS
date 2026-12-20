#pragma once
#ifdef _WIN32
#define API __declspec(dllexport)
#else
#define API __attribute__((visibility("default")))
#endif
#ifdef __cplusplus
extern "C" {
#endif
API int dwds119_abi(void);
API void* dwds119_open(const char* utf8_path);
/* UTF-8 newline-separated analyses, byte count; 0=no analysis, negative=error. No partial output. */
API int dwds119_analyze(void* handle,const char* utf8_word,char* output,int capacity);
API void dwds119_close(void* handle);
#ifdef __cplusplus
}
#endif
