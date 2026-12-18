# Hospital IoT Platform

A learning project: medical infusion pumps that prove their identity with certificates, get a hospital
certificate, and send telemetry over MQTT.

```
Admin Web App ──► Device API ──► PostgreSQL (device_db)
                    ▲  │
   provisioning     │  └─ Hospital CA signs the pump's operational certificate
   (mTLS, :7003)    │
                  Pump ──MQTT over mTLS (:8883)──► Mosquitto ──► Telemetry Worker
```

| Project | Folder | Address |
|---|---|---|
| Device API (registration and provisioning) | `src/DeviceApi` | https://localhost:7001 (admin), https://localhost:7003 (devices, mTLS) |
| Admin Web App (register devices, no sign-in) | `src/AdminWebApp` | https://localhost:7002 |
| Telemetry Worker (reads MQTT telemetry) | `src/TelemetryWorker` | - |
| Pump simulator (plays a pump during provisioning) | `tools/PumpSimulator` | - |
| Developer setup (database, certificates, reset) | `tools/DevSetup` | - |
| Mosquitto configuration | `infra/mosquitto` | mqtts://127.0.0.1:8883 |

---

## 1. Install the prerequisites (once)

| Software | Why | Get it |
|---|---|---|
| .NET 10 SDK, version 10.0.103 or later | Builds and runs everything (`global.json` pins it; check with `dotnet --version`) | https://dotnet.microsoft.com/download |
| HTTPS development certificate | Lets the Device API and Admin Web App use HTTPS on localhost, trusted by your browser and by each other | `dotnet dev-certs https --trust` (click **Yes** in the Windows prompt) |
| PostgreSQL | The Device API's database | https://www.postgresql.org/download/windows/ (remember the `postgres` password you choose) |
| Git for Windows | Provides `openssl.exe`, used for certificates | `winget install Git.Git` |
| dotnet-ef | Applies database migrations | `dotnet tool install --global dotnet-ef` |
| Mosquitto | The MQTT broker | https://mosquitto.org/download/ |
| MQTTX (optional) | A desktop MQTT client for manual testing | https://mqttx.app |

The Mosquitto installer also starts a Windows service on port 1883 **without any security**. We run our own
secure broker instead, so if you have admin rights, stop that service (PowerShell as administrator):

```powershell
Stop-Service mosquitto; Set-Service mosquitto -StartupType Disabled
```

Without admin rights you can leave it: started without a configuration, Mosquitto 2.x only accepts connections
from this computer. `DevSetup check` keeps showing a warning about it.

## 2. Set up your machine (once)

### Before you start

- [ ] Everything in section 1 is installed, and the PostgreSQL service is running.
- [ ] You know the password of the `postgres` superuser (you chose it when installing PostgreSQL).
- [ ] You are ready to choose **two new passphrases** (at least 8 characters), one for each CA. Write them down
      somewhere safe: you need the manufacturer one for every new pump, and a lost passphrase means starting over.
- [ ] The Device API and Mosquitto are not running.
- [ ] Your terminal is in the repository root: the prompt ends in `HospitalIoT>`.

`DevSetup` checks the installed software itself before it changes anything, and tells you how to install what
is missing. It cannot check the .NET SDK: without the right SDK it does not start at all.

### Run the setup

From the repository root:

```powershell
dotnet run --project tools/DevSetup -- all
```

It checks the prerequisites, then:

1. **database**: asks for the `postgres` password, creates the `deviceapi` role and `device_db`, saves the
   connection string in the Device API's user-secrets and applies the migrations.
2. **certificates**: creates both CAs (you choose a passphrase for each, and must remember them), the MQTT broker,
   Telemetry Worker and monitor certificates, and saves the hospital CA passphrase in the Device API's user-secrets.

Every step skips what already exists, so it is safe to run again. Check your setup at any time with:

```powershell
dotnet run --project tools/DevSetup -- check
```

Secrets (database password, hospital CA passphrase) live only in user-secrets in your Windows profile, never in
the repository. Certificates and keys live in `pki/out/`, which git ignores.

### Start over

To delete everything the setup created and begin again (stop the Device API, Mosquitto and the Telemetry Worker
first):

```powershell
dotnet run --project tools/DevSetup -- reset
```
```powershell
dotnet run --project tools/DevSetup -- all
```

`reset` lists what it will delete and asks you to type `reset`. It drops `device_db` and the `deviceapi` role,
deletes `pki/out/` and removes both Device API secrets. Use `reset database` or `reset certificates` to reset
only one of them. Every registered device and certificate is lost, so pumps must be created, registered and
provisioned again.

## 3. Run the system

Each in its own terminal, from the repository root:

```powershell
dotnet run --project src/DeviceApi --launch-profile https
```
```powershell
dotnet run --project src/AdminWebApp --launch-profile https
```
```powershell
dotnet run --project tools/DevSetup -- mosquitto
```
```powershell
dotnet run --project src/TelemetryWorker
```

Every command here starts with a path relative to the repository root (`src/...`, `tools/...`), so first check
that your prompt ends in `HospitalIoT>`. `DevSetup mosquitto` finds Mosquitto, checks its certificates exist and
starts it from the repository root, because `infra/mosquitto/mosquitto.conf` uses paths relative to it. Ctrl+C
stops it.

## 4. Onboard a pump

**a. The factory makes the pump** (asks for the manufacturer CA passphrase):

```powershell
dotnet run --project tools/DevSetup -- pump SN-PUMP-5002
```

It prints the values to register and saves them in `pki/out/pumps/SN-PUMP-5002/registration.json`.

**b. The admin registers it**: open https://localhost:7002, choose **Register device** and enter those values.
Note the DeviceId it gets, for example `DEVICE-1020`.

**c. The pump provisions itself** (needs the Device API running):

```powershell
dotnet run --project tools/PumpSimulator -- SN-PUMP-5002 DEVICE-1020
```

The pump creates its own operational key and CSR, logs in with its manufacturer certificate (mTLS) and receives
its hospital certificate (`operational.crt`).

**d. The pump sends telemetry**: in MQTTX, create a connection:

| Field | Value |
|---|---|
| Host | `mqtts://` `127.0.0.1` (not `localhost`: it may resolve to IPv6, where the broker does not listen) |
| Port | `8883` |
| Client ID | the DeviceId, e.g. `DEVICE-1020` |
| SSL/TLS, SSL Secure | on |
| Certificate | Self signed |
| CA file | `pki/out/pumps/SN-PUMP-5002/hospital-ca.crt` |
| Client certificate / key | `pki/out/pumps/SN-PUMP-5002/operational.crt` / `operational.key` |

Publish to `devices/DEVICE-1020/telemetry`, for example `{"heartRate": 72, "infusionRate": 5.0}`. The Telemetry
Worker logs it. To watch messages yourself, make a second MQTTX connection with the monitor certificate
(`pki/out/services/telemetry-monitor/`), CA file `pki/out/hospital-ca/ca.crt`, and subscribe to
`devices/+/telemetry`.

---

## Certificates: what, when and who

```
MedTech Manufacturer CA ──signs──► pump IDevID           "born as SN-PUMP-5002"     used once, to provision
Hospital CA ─────────────signs──► pump operational cert  "works here as DEVICE-1020" used for MQTT
                         signs──► MQTT broker cert       the pumps check they talk to the real broker
                         signs──► telemetry-worker cert  the worker logs in to the broker
                         signs──► telemetry-monitor cert you log in to the broker with MQTTX
```

| Certificate | Created by | When | Files in `pki/out/` | Used by |
|---|---|---|---|---|
| Manufacturer root CA | `DevSetup certificates` | Once per machine | `manufacturer-ca/ca.crt`, `ca.key` (encrypted) | Signs pump IDevIDs; the Device API trusts it for provisioning |
| Hospital root CA | `DevSetup certificates` | Once per machine | `hospital-ca/ca.crt`, `ca.key` (encrypted) | Signs everything inside the hospital; trusted by Mosquitto and the worker |
| Pump IDevID | `DevSetup pump <serial>` | Once per new pump | `pumps/<serial>/idevid.crt`, `.key`, `registration.json` | The pump, to log in for provisioning |
| Pump operational | The Device API, during provisioning (via the PumpSimulator) | Once per pump, after registration | `pumps/<serial>/operational.crt`, `.key`, `hospital-ca.crt` | The pump, to connect to MQTT |
| MQTT broker | `DevSetup certificates` | Once per machine | `services/mqtt-broker/` | Mosquitto (`serverAuth`, valid for localhost and 127.0.0.1) |
| Telemetry Worker | `DevSetup certificates` | Once per machine | `services/telemetry-worker/` | The Telemetry Worker (`clientAuth`) |
| Telemetry monitor | `DevSetup certificates` | Once per machine | `services/telemetry-monitor/` | You, in MQTTX, read-only |

Only the two CA keys have a passphrase: people use them rarely. Device and service keys are used automatically,
so they are protected by the folder permissions instead (and in a real pump by a secure chip).

To see what is inside any certificate:

```powershell
dotnet run --project tools/DevSetup -- show pki/out/services/mqtt-broker/mqtt-broker.crt
```

The service certificates are valid for one year. To renew one, delete its folder under `pki/out/services/` and run
`DevSetup certificates` again. Never delete a CA folder unless you mean to start over: every certificate it
signed stops being trusted.

## MQTT topics and permissions

The broker uses each client's certificate CN as its username. `infra/mosquitto/acl.conf`:

| Client | May |
|---|---|
| Any device (`DEVICE-xxxx`) | publish to `devices/<its own DeviceId>/telemetry` only |
| `telemetry-worker`, `telemetry-monitor` | read `devices/+/telemetry` |

The topic contains only the DeviceId. Which ward or hospital a device belongs to comes from the database, so a
pump that is moved needs no change, and a pump cannot claim a wrong location.

## Troubleshooting

| Problem | Cause and fix |
|---|---|
| `The file is locked by: "DeviceApi (1234)"` when building | The app is still running. Stop it (Ctrl+C) before building, running again or applying migrations. |
| A relative path is "not found" | The terminal is in another folder. Check the prompt and `cd` to the repository root. |
| `The provided file path does not exist: tools/DevSetup` or `Unable to open config file` | The terminal is not in the repository root. Run `cd C:\path\to\HospitalIoT` first. |
| `Port 8883 is already in use` | The broker already runs in another terminal. |
| MQTTX connects to nothing, and Mosquitto logs nothing | Use host `127.0.0.1`, not `localhost`. |
| Provisioning returns 503 | The hospital CA passphrase is missing or wrong in user-secrets. Run `DevSetup certificates` (it saves it) or `DevSetup check`. |
| Provisioning returns 403 | The pump is not registered, or the registered certificate details do not match its IDevID. |
| Provisioning returns 409 | The pump is already provisioned with a different key. Renewal is not implemented yet. |
| The browser says the Admin Web App is not secure, or it cannot reach the Device API (SSL error) | The HTTPS development certificate is missing or not trusted. Run `dotnet dev-certs https --trust`. |
| `Connection string 'DeviceDb' is missing` | Run `dotnet run --project tools/DevSetup -- database`. |
