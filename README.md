# Phoebus.Setup

First-boot setup web app for Phoebus Linux appliances.

## Publish

```bash
dotnet publish -c Release -r linux-x64 --self-contained false
```

## Deploy Notes

- Deploy published output to `/opt/phoebus-setup`.
- Install the included `Phoebus.Setup.service` under `/etc/systemd/system/`.
- Enable service:

```bash
sudo systemctl daemon-reload
sudo systemctl enable Phoebus.Setup.service
sudo systemctl start Phoebus.Setup.service
```

Service startup is blocked automatically once `/etc/phoebus/config.json` exists.
