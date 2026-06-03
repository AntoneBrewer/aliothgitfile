cmake_minimum_required(VERSION 3.15)
project(AlisaGramNative LANGUAGES CXX)

add_library(AlisaGramNative SHARED src/engagement.cpp)

target_compile_features(AlisaGramNative PRIVATE cxx_std_17)

target_compile_definitions(AlisaGramNative PRIVATE ALISAGRAMNATIVE_EXPORTS)
set_target_properties(AlisaGramNative PROPERTIES OUTPUT_NAME "AlisaGramNative")
