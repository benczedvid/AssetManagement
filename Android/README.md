# Eszköz-ügynök (Android)

Kis, felület nélküli Android alkalmazás, amely a PDT-k (Zebra TC57, Urovo DT50) adatait küldi az
AssetManagement szervernek. Az első modul az **akkumulátor-állapot**; további modulok a
`core/AgentModule` felületen keresztül adhatók hozzá (`core/AgentModules.kt`).

## Mit küld

Óránként (Intune-ban állítható, legalább 15 perc) a `POST /api/device-agent/battery-status` végpontra:

| Adat | Forrás | Zebra TC57 | Urovo DT50 (Android 13) |
|---|---|---|---|
| Töltöttség %, töltési állapot, táp, hőmérséklet, feszültség, Android „health” | `ACTION_BATTERY_CHANGED` szabványos mezők | ✓ | ✓ |
| Akku állapot % (`health_percentage`), kapacitás, akku sorozatszám, gyártási dátum, selejtezési jelzés | Zebra battery intent extrák | PowerPrecision+ akkun | – |
| Töltési ciklus | Zebra `battery_usage_numb` (csak régi PowerPrecision akku), vagy Android 14 `EXTRA_CYCLE_COUNT`; egyébként a szerver becsli: összes töltés / névleges kapacitás | ✓ (becsült is lehet) | – (Android 13) |

Urovo-specifikus akkumulátor API-t nem használ, mert az Urovo nem publikál ilyet.

## Build

Android Studio (vagy `./gradlew assembleRelease`) – Android SDK 35 kell. Az APK-t a céges kulccsal kell aláírni.
A `BatteryStatusParser` unit tesztjei: `./gradlew test`.

## Telepítés Intune-ból

1. **App feltöltése**: Managed Google Play **privát app**-ként (Apps > Android > Add > Managed Google Play app >
   Private apps), „Required” hozzárendeléssel a PDT csoportokra. A Google 10–20 perc alatt dolgozza fel.
   A közvetlen LOB (.apk) telepítés dedikált eszközön nálunk nem települt (2026-12-21, „Waiting for install status”).
   Minden új verziónál a `versionCode`-ot növelni kell (`app/build.gradle.kts`).
2. **App configuration policy** (Managed devices, Android Enterprise), Configuration designer:

   | Kulcs | Típus | Érték |
   |---|---|---|
   | `serverUrl` | string | pl. `https://assetmanagement.<domain>` (perjel nélkül) |
   | `apiKey` | string | a szerver `DeviceAgent:ApiKeys` listájában szereplő kulcs |
   | `serialNumber` | **variable** | **Serial number** |
   | `reportIntervalMinutes` | integer | 60 |

   A sorozatszámot azért az Intune adja, mert Android 10 óta egy alkalmazás nem olvashatja ki maga.
   A szerver ez alapján találja meg az eszközt (`Asset.SerialNumber`), ezért a kettőnek egyeznie kell.
3. **Akkumulátor-optimalizálás alóli kivétel**: különben a Doze mód késleltetheti a küldést.
   Zebrán MX-szel (Power Manager / App Manager „battery optimization” whitelist) vagy Intune OEMConfig-gal.
4. **Első indítás**: egy frissen telepített Android app nem fut, amíg egyszer el nem indítják vagy az eszköz
   újra nem indul. Az app indítóikonja („Eszköz-ügynök”) erre való: megnyitáskor elindítja az ütemezést,
   azonnal küld egy jelentést, kiírja az utolsó sikeres küldés idejét, majd bezárul. Saját képernyője nincs.
   Managed Home Screen alatt nem kell az engedélyezett appok közé felvenni.

## Szerver beállítás

`appsettings` / titokkezelő:

```json
"DeviceAgent": {
  "ApiKeys": [ "<hosszú véletlen kulcs>" ],
  "BatteryReadingRetentionDays": 730,
  "TimeZoneId": "Europe/Budapest"
}
```

A kulcsot ne az `appsettings.json`-ba írd. Docker Compose-zal a `.env` fájlba kerül `DEVICEAGENT_APIKEY=<kulcs>` sorként (a `docker-compose.yml` ezt adja át `DeviceAgent__ApiKeys__0` néven); fejlesztéskor user secretsbe. Több kulcs is
érvényes lehet egyszerre, így cserénél nincs kiesés.

## Ellenőrizendő élesítés előtt

- Egy TC57-en: `adb shell dumpsys battery` és debug build logcat (`BatteryReport` tag) – valóban jönnek-e a Zebra extrák MX 15.3 alatt.
- Egy DT50-en ugyanez: mely szabványos mezők töltöttek.
