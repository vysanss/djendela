/*
 * dnssd.dll untuk djendela.
 *
 * UxPlay mengumumkan dirinya ke iPhone lewat API Bonjour (dnssd.dll). File ini menyediakan
 * tujuh fungsi yang dipakai UxPlay, lalu meneruskannya ke mDNS bawaan Windows 10/11 (dnsapi).
 * Jadi user tidak perlu memasang Bonjour.
 *
 * Nama dan bentuk fungsinya mengikuti dns_sd.h; isinya ditulis sendiri untuk djendela.
 */
#define WIN32_LEAN_AND_MEAN
#define UNICODE
#include <winsock2.h>
#include <windows.h>
#include <windns.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define API __declspec(dllexport)
#define MAX_KEYS 64
#define REGISTER_TIMEOUT_MS 10000
#define DEREGISTER_TIMEOUT_MS 2000

/* Kode error dari dns_sd.h */
enum { ERR_NONE = 0, ERR_UNKNOWN = -65537, ERR_NO_MEMORY = -65539, ERR_BAD_PARAM = -65540 };

/* ---- TXT record: deretan "panjang, lalu key=value" ---- */

typedef struct { uint8_t *data; uint16_t length; } TxtRecord;
_Static_assert(sizeof(TxtRecord) <= 16, "harus muat di TXTRecordRef");

API void WINAPI TXTRecordCreate(TxtRecord *txt, uint16_t size, void *buffer)
{
    (void) size; (void) buffer; /* memori selalu diatur sendiri */
    txt->data = NULL;
    txt->length = 0;
}

API void WINAPI TXTRecordDeallocate(TxtRecord *txt)
{
    free(txt->data);
    txt->data = NULL;
    txt->length = 0;
}

API int32_t WINAPI TXTRecordSetValue(TxtRecord *txt, const char *key, uint8_t value_size, const void *value)
{
    size_t key_size = strlen(key);
    size_t entry = key_size + (value ? 1u + value_size : 0u);
    if (key_size == 0 || entry > 255) return ERR_BAD_PARAM;

    /* Key yang sudah ada diganti, bukan ditulis dua kali. */
    for (size_t at = 0; at < txt->length;) {
        size_t size = 1u + txt->data[at];
        const char *old = (const char *) txt->data + at + 1;
        if (size > key_size && _strnicmp(old, key, key_size) == 0
            && (size == key_size + 1 || old[key_size] == '=')) {
            memmove(txt->data + at, txt->data + at + size, txt->length - at - size);
            txt->length = (uint16_t) (txt->length - size);
            break;
        }
        at += size;
    }

    if (txt->length + entry + 1 > UINT16_MAX) return ERR_BAD_PARAM;
    uint8_t *data = realloc(txt->data, txt->length + entry + 1);
    if (!data) return ERR_NO_MEMORY;
    txt->data = data;
    data += txt->length;
    *data++ = (uint8_t) entry;
    memcpy(data, key, key_size);
    if (value) {
        data[key_size] = '=';
        memcpy(data + key_size + 1, value, value_size);
    }
    txt->length = (uint16_t) (txt->length + entry + 1);
    return ERR_NONE;
}

API uint16_t WINAPI TXTRecordGetLength(const TxtRecord *txt) { return txt->length; }
API const void *WINAPI TXTRecordGetBytesPtr(const TxtRecord *txt) { return txt->data; }

/* ---- Pendaftaran layanan ---- */

typedef struct {
    DNS_SERVICE_REGISTER_REQUEST request;
    DNS_SERVICE_CANCEL cancel;
    HANDLE done;
    DWORD status;
} Service;

static wchar_t *to_wide(const char *text, int size)
{
    int count = MultiByteToWideChar(CP_UTF8, 0, text, size, NULL, 0);
    wchar_t *wide = calloc((size_t) count + 1, sizeof(wchar_t));
    if (wide) MultiByteToWideChar(CP_UTF8, 0, text, size, wide, count);
    return wide;
}

static void WINAPI on_complete(DWORD status, void *context, DNS_SERVICE_INSTANCE *instance)
{
    Service *service = context;
    if (instance) DnsServiceFreeInstance(instance);
    service->status = status;
    SetEvent(service->done);
}

static DNS_SERVICE_INSTANCE *create_instance(const char *name, const char *type, uint16_t port,
                                             const uint8_t *txt, uint16_t txt_size)
{
    wchar_t *keys[MAX_KEYS] = {0}, *values[MAX_KEYS] = {0};
    wchar_t host[256 + 6];
    DWORD host_size = 256, count = 0;
    DNS_SERVICE_INSTANCE *instance = NULL;

    for (uint32_t at = 0; at < txt_size && count < MAX_KEYS; at += 1u + txt[at]) {
        const char *entry = (const char *) txt + at + 1;
        const char *equals = memchr(entry, '=', txt[at]);
        int key_size = equals ? (int) (equals - entry) : txt[at];
        keys[count] = to_wide(entry, key_size);
        values[count] = to_wide(equals ? equals + 1 : "", equals ? txt[at] - key_size - 1 : 0);
        if (!keys[count] || !values[count++]) goto end;
    }

    size_t size = strlen(name) + strlen(type) + sizeof("..local");
    char *full = malloc(size);
    if (!full) goto end;
    strcpy(full, name);
    /* mDNS Windows memotong nama di titik pertama, jadi titiknya diganti spasi. */
    for (char *c = full; *c; c++) if (*c == '.') *c = ' ';
    strcat(full, ".");
    strcat(full, type);
    strcat(full, ".local");
    wchar_t *wide = to_wide(full, -1);
    free(full);
    if (wide && GetComputerNameExW(ComputerNameDnsHostname, host, &host_size)) {
        wcscat(host, L".local");
        instance = DnsServiceConstructInstance(wide, host, NULL, NULL, port, 0, 0, count,
                                               (PCWSTR *) keys, (PCWSTR *) values);
    }
    free(wide);
end:
    for (DWORD i = 0; i < MAX_KEYS; i++) {
        free(keys[i]);
        free(values[i]);
    }
    return instance;
}

API void WINAPI DNSServiceRefDeallocate(Service *service)
{
    if (!service) return;
    ResetEvent(service->done);
    if (DnsServiceDeRegister(&service->request, NULL) == DNS_REQUEST_PENDING
        && WaitForSingleObject(service->done, DEREGISTER_TIMEOUT_MS) != WAIT_OBJECT_0)
        return; /* Windows masih memakai memorinya, jadi jangan dibebaskan. */
    DnsServiceFreeInstance(service->request.pServiceInstance);
    CloseHandle(service->done);
    free(service);
}

API int32_t WINAPI DNSServiceRegister(Service **ref, uint32_t flags, uint32_t interface_index,
                                      const char *name, const char *type, const char *domain, const char *host,
                                      uint16_t port, uint16_t txt_size, const void *txt,
                                      void *callback, void *context)
{
    (void) flags; (void) domain; (void) host; (void) callback; (void) context;
    *ref = NULL;
    if (!name || !type) return ERR_BAD_PARAM;

    Service *service = calloc(1, sizeof(*service));
    if (!service) return ERR_NO_MEMORY;
    service->done = CreateEventW(NULL, TRUE, FALSE, NULL);
    service->request.Version = DNS_QUERY_REQUEST_VERSION1;
    service->request.InterfaceIndex = interface_index;
    service->request.pServiceInstance = create_instance(name, type, ntohs(port), txt, txt_size);
    service->request.pRegisterCompletionCallback = on_complete;
    service->request.pQueryContext = service;
    if (!service->done || !service->request.pServiceInstance) {
        if (service->request.pServiceInstance) DnsServiceFreeInstance(service->request.pServiceInstance);
        if (service->done) CloseHandle(service->done);
        free(service);
        return ERR_UNKNOWN;
    }

    DWORD status = DnsServiceRegister(&service->request, &service->cancel);
    if (status == DNS_REQUEST_PENDING) {
        if (WaitForSingleObject(service->done, REGISTER_TIMEOUT_MS) != WAIT_OBJECT_0) {
            DnsServiceRegisterCancel(&service->cancel);
            return ERR_UNKNOWN; /* callback bisa datang belakangan, jadi memorinya dibiarkan */
        }
        status = service->status;
    }
    if (status != ERROR_SUCCESS) {
        DnsServiceFreeInstance(service->request.pServiceInstance);
        CloseHandle(service->done);
        free(service);
        return ERR_UNKNOWN;
    }
    *ref = service;
    return ERR_NONE;
}
