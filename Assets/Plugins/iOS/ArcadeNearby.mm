#import <Foundation/Foundation.h>
#import <Network/Network.h>
#include <arpa/inet.h>
#include <fcntl.h>
#include <unistd.h>

// Keep NGO's datagrams intact. Only the two endpoints of this adapter use loopback.
// Network.framework selects a local route to a named Bonjour service, including
// peer-to-peer Wi-Fi when the access point isolates its wireless clients.
namespace {
const char *service = "_arcade-p2p._udp";
dispatch_queue_t queue() {
    static dispatch_queue_t q = dispatch_queue_create("arcade.nearby", DISPATCH_QUEUE_SERIAL);
    return q;
}
nw_listener_t listener;
nw_browser_t browser;
nw_connection_t channel;
NSMutableDictionary<NSString *, nw_browse_result_t> *rooms;
dispatch_source_t input;
sockaddr_in local;
int fd = -1;
unsigned generation, sequence;
bool server, accepted;
NSString *status = @"Inactif";
NSString *lastError;
uint64_t tx, rx;

void error(NSString *part, nw_error_t e) {
    lastError = [NSString stringWithFormat:@"%@ domaine %d code %d", part,
        (int)nw_error_get_error_domain(e), nw_error_get_error_code(e)];
}

nw_parameters_t parameters() {
    auto p = nw_parameters_create_secure_udp(NW_PARAMETERS_DISABLE_PROTOCOL, NW_PARAMETERS_DEFAULT_CONFIGURATION);
    nw_parameters_set_include_peer_to_peer(p, true);
    nw_parameters_set_service_class(p, nw_service_class_responsive_data);
    nw_parameters_prohibit_interface_type(p, nw_interface_type_cellular);
    return p;
}

void disconnect() {
    ++sequence;
    if (channel) nw_connection_cancel(channel);
    channel = nil;
}

void stopBrowse() {
    if (browser) nw_browser_cancel(browser);
    browser = nil;
    rooms = nil;
}

void stop() {
    ++generation;
    stopBrowse();
    disconnect();
    if (listener) nw_listener_cancel(listener);
    listener = nil;
    if (input) dispatch_source_cancel(input);
    input = nil;
    fd = -1;
    accepted = false;
    status = @"Inactif";
}

void receive(unsigned id) {
    nw_connection_receive_message(channel, ^(dispatch_data_t content, nw_content_context_t context, bool end, nw_error_t e) {
        if (sequence != id) return;
        if (e) { error(@"Réception", e); disconnect(); return; }
        if (content && local.sin_port && dispatch_data_get_size(content) <= 2048) {
            const void *bytes = nullptr;
            size_t length = 0;
            dispatch_data_t map __attribute__((objc_precise_lifetime)) = dispatch_data_create_map(content, &bytes, &length);
            if (map && length > 0) {
                if (sendto(fd, bytes, length, 0, (sockaddr *)&local, sizeof(local)) < 0)
                    lastError = [NSString stringWithFormat:@"UDP local errno %d", errno];
                else ++rx;
            }
        }
        if (content) receive(id);
        else disconnect();
    });
}

void attach(nw_connection_t c) {
    channel = c;
    unsigned id = ++sequence;
    nw_connection_set_queue(c, queue());
    nw_connection_set_state_changed_handler(c, ^(nw_connection_state_t s, nw_error_t e) {
        if (sequence != id) return;
        if (e) error(@"Lien", e);
        if (s == nw_connection_state_ready) {
            if (!server) stopBrowse();
            status = @"Lien prêt";
            auto path = nw_connection_copy_current_path(channel);
            if (path) nw_path_enumerate_interfaces(path, ^bool(nw_interface_t iface) {
                status = [NSString stringWithFormat:@"Lien %s", nw_interface_get_name(iface)];
                return false;
            });
            receive(id);
        } else if (s == nw_connection_state_failed || s == nw_connection_state_cancelled) {
            status = @"Lien fermé";
            disconnect();
        }
    });
    nw_connection_start(c);
    // A stranger or a failed handshake must never reserve the room indefinitely.
    if (server) dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 12 * NSEC_PER_SEC), queue(), ^{
        if (sequence == id && !accepted) disconnect();
    });
}

uint16_t openSocket(uint16_t port) {
    tx = rx = 0;
    lastError = nil;
    local = {};
    local.sin_family = AF_INET;
    local.sin_len = sizeof(local);
    local.sin_addr.s_addr = htonl(INADDR_LOOPBACK);
    int s = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (s < 0 || fcntl(s, F_SETFL, O_NONBLOCK) < 0 || bind(s, (sockaddr *)&local, sizeof(local))) {
        lastError = [NSString stringWithFormat:@"Ouverture UDP local errno %d", errno];
        if (s >= 0) close(s);
        return 0;
    }
    sockaddr_in bound = {};
    socklen_t size = sizeof(bound);
    if (getsockname(s, (sockaddr *)&bound, &size)) { close(s); return 0; }
    fd = s;
    local.sin_port = htons(port);
    server = port != 0;
    input = dispatch_source_create(DISPATCH_SOURCE_TYPE_READ, s, 0, queue());
    dispatch_source_set_cancel_handler(input, ^{ close(s); });
    dispatch_source_set_event_handler(input, ^{
        if (s != fd) return;
        uint8_t bytes[2048];
        for (int i = 0; i < 32; ++i) {
            sockaddr_in source = {};
            socklen_t len = sizeof(source);
            ssize_t n = recvfrom(s, bytes, sizeof(bytes), 0, (sockaddr *)&source, &len);
            if (n <= 0) break;
            if (!channel || source.sin_addr.s_addr != htonl(INADDR_LOOPBACK)) continue;
            if (!local.sin_port) local.sin_port = source.sin_port;
            if (local.sin_port != source.sin_port) continue;
            auto data = dispatch_data_create(bytes, n, queue(), DISPATCH_DATA_DESTRUCTOR_DEFAULT);
            unsigned id = sequence;
            nw_connection_send(channel, data, NW_CONNECTION_DEFAULT_MESSAGE_CONTEXT, true, ^(nw_error_t e) {
                if (sequence != id) return;
                if (e) error(@"Envoi", e);
                else ++tx;
            });
        }
    });
    dispatch_resume(input);
    return ntohs(bound.sin_port);
}
}

extern "C" void ArcadeNearbyStop() { dispatch_sync(queue(), ^{ stop(); }); }
extern "C" void ArcadeNearbyAccepted() {
    dispatch_sync(queue(), ^{
        accepted = true;
        if (listener) nw_listener_set_advertise_descriptor(listener, nil);
        if (!channel) stop();
    });
}

extern "C" void ArcadeNearbyHost(const char *alias, uint16_t port) {
    dispatch_sync(queue(), ^{
        stop();
        if (!openSocket(port)) return;
        unsigned gen = generation;
        status = @"Publication…";
        auto p = parameters();
        listener = nw_listener_create_with_port("47778", p);
        if (!listener) { lastError = @"Création écoute Apple impossible"; return; }
        nw_listener_set_queue(listener, queue());
        auto descriptor = nw_advertise_descriptor_create_bonjour_service(alias, service, "local.");
        nw_listener_set_advertise_descriptor(listener, descriptor);
        nw_listener_set_state_changed_handler(listener, ^(nw_listener_state_t s, nw_error_t e) {
            if (gen != generation) return;
            if (e) error(@"Publication", e);
            if (s == nw_listener_state_ready) status = [NSString stringWithFormat:@"Écoute UDP %u", nw_listener_get_port(listener)];
        });
        nw_listener_set_advertised_endpoint_changed_handler(listener, ^(nw_endpoint_t endpoint, bool added) {
            if (gen == generation && added && !channel) status = [NSString stringWithFormat:@"Publié UDP %u", nw_listener_get_port(listener)];
        });
        nw_listener_set_new_connection_handler(listener, ^(nw_connection_t c) {
            if (gen != generation || channel || accepted) { nw_connection_cancel(c); return; }
            attach(c);
        });
        nw_listener_start(listener);
    });
}

extern "C" void ArcadeNearbyBrowse() {
    dispatch_sync(queue(), ^{
        stop();
        tx = rx = 0;
        lastError = nil;
        status = @"Recherche…";
        rooms = [NSMutableDictionary dictionary];
        auto descriptor = nw_browse_descriptor_create_bonjour_service(service, "local.");
        browser = nw_browser_create(descriptor, parameters());
        if (!browser) { lastError = @"Création recherche Apple impossible"; return; }
        unsigned gen = generation;
        nw_browser_set_queue(browser, queue());
        nw_browser_set_state_changed_handler(browser, ^(nw_browser_state_t s, nw_error_t e) {
            if (gen != generation || !browser) return;
            if (e) error(@"Recherche", e);
            if (s == nw_browser_state_ready) status = @"Recherche active";
        });
        nw_browser_set_browse_results_changed_handler(browser, ^(nw_browse_result_t old, nw_browse_result_t result, bool complete) {
            if (gen != generation || !browser) return;
            if (old) {
                auto endpoint = nw_browse_result_copy_endpoint(old);
                [rooms removeObjectForKey:@(nw_endpoint_get_bonjour_service_name(endpoint))];
            }
            if (result && rooms.count < 24) {
                auto endpoint = nw_browse_result_copy_endpoint(result);
                rooms[@(nw_endpoint_get_bonjour_service_name(endpoint))] = result;
            }
        });
        nw_browser_start(browser);
    });
}

extern "C" uint16_t ArcadeNearbyConnect(const char *name) {
    __block uint16_t port = 0;
    dispatch_sync(queue(), ^{
        auto result = rooms[@(name)];
        auto endpoint = result ? nw_browse_result_copy_endpoint(result) : nil;
        if (!endpoint) { lastError = @"Salle disparue"; return; }
        port = openSocket(0);
        if (!port) return;
        status = @"Connexion…";
        // Keep browsing while the service resolves. Use IPv6 for the link-local peer route.
        auto p = parameters();
        __block nw_interface_t discovered = nil;
        nw_browse_result_enumerate_interfaces(result, ^bool(nw_interface_t iface) {
            if (!discovered || nw_interface_get_type(iface) == nw_interface_type_other) discovered = iface;
            return true;
        });
        if (discovered) status = [NSString stringWithFormat:@"Via %s", nw_interface_get_name(discovered)];
        auto stack = nw_parameters_copy_default_protocol_stack(p);
        auto ip = nw_protocol_stack_copy_internet_protocol(stack);
        nw_ip_options_set_version(ip, nw_ip_version_6);
        auto c = nw_connection_create(endpoint, p);
        if (c) {
            unsigned gen = generation;
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 800 * NSEC_PER_MSEC), queue(), ^{
                if (gen == generation) attach(c);
            });
        }
        else { lastError = @"Connexion Apple impossible"; port = 0; }
    });
    return port;
}

extern "C" void ArcadeNearbyRead(char *buffer, int length) {
    dispatch_sync(queue(), ^{
        NSMutableArray *names = [NSMutableArray array];
        for (NSString *name in rooms) if (![name containsString:@"\n"]) [names addObject:name];
        [names sortUsingSelector:@selector(compare:)];
        NSString *text = [NSString stringWithFormat:@"%@ ↑%llu ↓%llu\n%@\n%@", status, tx, rx,
            lastError ?: @"", [names componentsJoinedByString:@"\n"]];
        [text getCString:buffer maxLength:length encoding:NSUTF8StringEncoding];
    });
}
