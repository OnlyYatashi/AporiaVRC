cmake_minimum_required(VERSION 3.20)

project(AporiaStandalone LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

# ---------------------------------------------------------------------------
# Dear ImGui (header/source only, no CMakeLists in the upstream repo)
# ---------------------------------------------------------------------------
include(FetchContent)

FetchContent_Declare(
    imgui
    GIT_REPOSITORY https://github.com/ocornut/imgui.git
    GIT_TAG        v1.93.1
    GIT_SHALLOW    TRUE
    GIT_SUBMODULES ""
)
FetchContent_MakeAvailable(imgui)

if(NOT TARGET imgui)
    add_library(imgui STATIC
        ${imgui_SOURCE_DIR}/imgui.cpp
        ${imgui_SOURCE_DIR}/imgui_draw.cpp
        ${imgui_SOURCE_DIR}/imgui_tables.cpp
        ${imgui_SOURCE_DIR}/imgui_widgets.cpp
        ${imgui_SOURCE_DIR}/backends/imgui_impl_win32.cpp
        ${imgui_SOURCE_DIR}/backends/imgui_impl_dx11.cpp
    )
    target_include_directories(imgui PUBLIC
        ${imgui_SOURCE_DIR}
        ${imgui_SOURCE_DIR}/backends
    )
    target_compile_definitions(imgui PRIVATE NOMINMAX)
    target_link_libraries(imgui PUBLIC d3d11 dxgi d3dcompiler)
endif()

# ---------------------------------------------------------------------------
# Aporia standalone client
# ---------------------------------------------------------------------------
add_executable(AporiaStandalone WIN32
    src/main.cpp
    src/AporiaConfig.cpp
    src/AporiaTheme.cpp
    src/AporiaAssets.cpp
    src/AporiaMenu.cpp
    src/AporiaQm.cpp
    src/Log.cpp
)

target_link_libraries(AporiaStandalone PRIVATE
    imgui
    d3d11
    dxgi
    d3dcompiler
    windowscodecs
    ole32
)

target_compile_definitions(AporiaStandalone PRIVATE
    NOMINMAX
    _CRT_SECURE_NO_WARNINGS
    APORIA_SOURCE_ASSETS="${CMAKE_CURRENT_SOURCE_DIR}/../assets"
)

if(MSVC)
    target_compile_options(AporiaStandalone PRIVATE /utf-8 /W3)
    target_compile_options(imgui PRIVATE /utf-8)
endif()

# Ship the current branding next to the executable.
set(APORIA_ASSETS
    "${CMAKE_CURRENT_SOURCE_DIR}/../assets/aporia_logo.png"
    "${CMAKE_CURRENT_SOURCE_DIR}/../assets/aporia_mark.png"
)

add_custom_command(TARGET AporiaStandalone POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E make_directory "$<TARGET_FILE_DIR:AporiaStandalone>/assets"
    COMMAND ${CMAKE_COMMAND} -E copy_if_different
            ${APORIA_ASSETS}
            "$<TARGET_FILE_DIR:AporiaStandalone>/assets"
    COMMENT "Copying Aporia branding assets"
)

source_group("src" FILES
    src/main.cpp
    src/AporiaConfig.cpp
    src/AporiaConfig.h
    src/AporiaTheme.cpp
    src/AporiaTheme.h
    src/AporiaAssets.cpp
    src/AporiaAssets.h
    src/AporiaMenu.cpp
    src/AporiaMenu.h
    src/AporiaQm.cpp
    src/AporiaQm.h
    src/IGameBridge.h
    src/Log.cpp
    src/Log.h
)
