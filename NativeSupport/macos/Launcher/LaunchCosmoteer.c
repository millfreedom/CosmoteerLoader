#include <dlfcn.h>
#include <errno.h>
#include <mach-o/dyld.h>
#include <pwd.h>
#include <stdbool.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/stat.h>
#include <unistd.h>

// The macOS ABI for the public .NET hostfxr hosting functions.
typedef void *hostfxr_handle;

struct hostfxr_initialize_parameters {
    size_t size;
    const char *host_path;
    const char *dotnet_root;
};

typedef int32_t (*hostfxr_initialize_fn)(int, const char **,
    const struct hostfxr_initialize_parameters *, hostfxr_handle *);
typedef int32_t (*hostfxr_run_fn)(hostfxr_handle);
typedef int32_t (*hostfxr_close_fn)(hostfxr_handle);

static const char steamAppId[] = "799600";
static const char steamRendererPath[] =
    "/Library/Application Support/Steam/Steam.AppBundle/Steam/Contents/MacOS/gameoverlayrenderer.dylib";

static void reportError(const char *operation)
{
    fprintf(stderr, "Cosmoteer launcher: %s: %s\n", operation, strerror(errno));
}

_Noreturn static void fail(const char *operation)
{
    reportError(operation);
    exit(EXIT_FAILURE);
}

static char *executablePath(void)
{
    uint32_t capacity = 0;
    _NSGetExecutablePath(NULL, &capacity);
    char *path = malloc(capacity);
    if (path == NULL) {
        fail("find the bundle executable");
    }

    if (_NSGetExecutablePath(path, &capacity) != 0) {
        errno = ENAMETOOLONG;
        fail("find the bundle executable");
    }
    char *resolved = realpath(path, NULL);
    if (resolved == NULL) {
        fail("resolve the bundle executable");
    }
    free(path);
    return resolved;
}

static char *childPath(const char *directory, const char *name)
{
    char *path = NULL;
    if (asprintf(&path, "%s/%s", directory, name) < 0) {
        fail("build an application path");
    }
    return path;
}

static const char *environmentPath(const char *name, bool optional)
{
    const char *path = getenv(name);
    if (path == NULL && optional) {
        return NULL;
    }
    if (path == NULL || path[0] != '/') {
        fprintf(stderr, "Cosmoteer launcher: %s needs an absolute path. Open the game through CosmoteerLoader.\n", name);
        exit(EXIT_FAILURE);
    }
    return path;
}

static bool hasArgument(int argc, char **argv, const char *name)
{
    for (int index = 1; index < argc; index++) {
        if (strcmp(argv[index], name) == 0) {
            return true;
        }
    }
    return false;
}

static const char *homeDirectory(void)
{
    const char *home = getenv("HOME");
    if (home != NULL && home[0] == '/') {
        return home;
    }
    const struct passwd *account = getpwuid(getuid());
    return account == NULL ? NULL : account->pw_dir;
}

static bool hasEnvironment(const char *name)
{
    const char *value = getenv(name);
    return value != NULL && value[0] != '\0';
}

static bool configureSteam(void)
{
    if (hasEnvironment("SteamAppId") || hasEnvironment("SteamGameId") ||
        hasEnvironment("SteamOverlayGameId")) {
        return false;
    }

    if (setenv("SteamAppId", steamAppId, 1) != 0 ||
        setenv("SteamGameId", steamAppId, 1) != 0) {
        reportError("set Steam app identity");
        return false;
    }

    const char *home = homeDirectory();
    char *renderer = NULL;
    if (home == NULL || asprintf(&renderer, "%s%s", home, steamRendererPath) < 0) {
        return false;
    }

    struct stat rendererInfo;
    if (strchr(renderer, ':') != NULL || stat(renderer, &rendererInfo) != 0 ||
        !S_ISREG(rendererInfo.st_mode) || access(renderer, R_OK) != 0 ||
        !dlopen_preflight(renderer)) {
        free(renderer);
        return false;
    }

    const char *libraries = getenv("DYLD_INSERT_LIBRARIES");
    char *combined = NULL;
    if (libraries != NULL && libraries[0] != '\0' &&
        asprintf(&combined, "%s:%s", libraries, renderer) < 0) {
        free(renderer);
        return false;
    }

    bool inserted = setenv("SteamOverlayGameId", steamAppId, 1) == 0 &&
        setenv("DYLD_INSERT_LIBRARIES", combined == NULL ? renderer : combined, 1) == 0;
    if (!inserted) {
        reportError("configure the Steam overlay");
    }
    free(combined);
    free(renderer);
    return inserted;
}

static int runManagedHost(const char *executable, const char *hostDirectory, int argc, char **argv)
{
    const char *dotnetRoot = environmentPath("COSMOTEER_LOADER_DOTNET_ROOT", true);
    const char *libraryPath = environmentPath("COSMOTEER_LOADER_HOSTFXR", true);
    char *bundledLibraryPath = NULL;
    if (libraryPath == NULL) {
        bundledLibraryPath = childPath(hostDirectory, "libhostfxr.dylib");
        libraryPath = bundledLibraryPath;
    }
    void *library = dlopen(libraryPath, RTLD_NOW | RTLD_LOCAL);
    if (library == NULL) {
        fprintf(stderr, "Cosmoteer launcher: open the .NET host at %s: %s\n", libraryPath, dlerror());
        exit(EXIT_FAILURE);
    }
    free(bundledLibraryPath);

    hostfxr_initialize_fn initialize = dlsym(library, "hostfxr_initialize_for_dotnet_command_line");
    hostfxr_run_fn run = dlsym(library, "hostfxr_run_app");
    hostfxr_close_fn closeContext = dlsym(library, "hostfxr_close");
    if (initialize == NULL || run == NULL || closeContext == NULL) {
        fprintf(stderr, "Cosmoteer launcher: the launcher .NET runtime is missing required hosting functions.\n");
        exit(EXIT_FAILURE);
    }

    char *runtimeConfig = childPath(hostDirectory, "CosmoteerLoader.runtimeconfig.json");
    char *depsFile = childPath(hostDirectory, "CosmoteerLoader.deps.json");
    char *managedHost = childPath(hostDirectory, "ManagedGameHost.dll");
    const char *options[] = {"exec", "--runtimeconfig", runtimeConfig, "--depsfile", depsFile, managedHost};
    const int optionCount = sizeof(options) / sizeof(options[0]);
    const bool addCachePath = !hasArgument(argc, argv, "--rootcachepath");
    const int argumentCount = optionCount + argc - 1 + (addCachePath ? 2 : 0);
    const char **arguments = calloc((size_t)argumentCount + 1, sizeof(*arguments));
    if (arguments == NULL) {
        fail("build the game arguments");
    }

    memcpy(arguments, options, sizeof(options));
    int firstGameArgument = optionCount;
    char *cache = NULL;
    if (addCachePath) {
        const char *home = homeDirectory();
        if (home == NULL) {
            errno = ENOENT;
            fail("find the user cache directory");
        }
        cache = childPath(home, "Library/Caches/Cosmoteer");
        arguments[firstGameArgument++] = "--rootcachepath";
        arguments[firstGameArgument++] = cache;
    }
    for (int index = 1; index < argc; index++) {
        arguments[firstGameArgument++] = argv[index];
    }

    struct hostfxr_initialize_parameters parameters = {sizeof(parameters), executable,
        dotnetRoot == NULL ? hostDirectory : dotnetRoot};
    hostfxr_handle context = NULL;
    int32_t result = initialize(argumentCount, arguments, &parameters, &context);
    if (result < 0 || context == NULL) {
        fprintf(stderr, "Cosmoteer launcher: initialize the .NET runtime: 0x%08x\n", (unsigned int)result);
        exit(EXIT_FAILURE);
    }

    result = run(context);
    closeContext(context);
    free(cache);
    free(arguments);
    free(managedHost);
    free(depsFile);
    free(runtimeConfig);
    return result;
}

int main(int argc, char **argv)
{
    char *executable = executablePath();
    if (setenv("DOTNET_ReadyToRun", "0", 1) != 0) {
        fail("enable JIT compilation for the installed game assemblies");
    }
    if (setenv("COSMOTEER_LOADER_MAC_LAUNCHER", executable, 1) != 0) {
        fail("set the game restart path");
    }
    if (chdir(environmentPath("COSMOTEER_LOADER_GAME_RESOURCES", false)) != 0) {
        fail("open the game resources directory");
    }
    environmentPath("COSMOTEER_LOADER_HOST_DIRECTORY", false);

    // dyld reads its insertion list at exec. Steam identity survives the replacement
    // and stops configureSteam from repeating it.
    if (!hasArgument(argc, argv, "--no-steam") && !hasArgument(argc, argv, "--nosteam") &&
        !hasArgument(argc, argv, "--freezelog") && configureSteam()) {
        execv(executable, argv);
        fail("restart the game process with the Steam overlay");
    }

    char *separator = strrchr(executable, '/');
    *separator = '\0';
    if (setenv("COSMOTEER_LOADER_MAC_SUPPORT", executable, 1) != 0) {
        fail("set the managed macOS support path");
    }
    *separator = '/';

    int result = runManagedHost(executable, environmentPath("COSMOTEER_LOADER_HOST_DIRECTORY", false), argc, argv);
    free(executable);
    return result;
}
