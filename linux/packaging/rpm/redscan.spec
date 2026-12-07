# Binär-RPM aus dem fertig gebauten usr/-Baum (siehe linux/packaging/stage.sh).
#   rpmbuild -bb --define "_version 1.0.0" --define "_stagedir /pfad/zu/stage" redscan.spec
%global debug_package %{nil}
%global __os_install_post %{nil}
%define _build_id_links none

Name:           redscan
Version:        %{_version}
Release:        1%{?dist}
Summary:        Netzwerk-Scanner im roten Design (Geräte, Hersteller, Ports, Dienste)
License:        GPL-3.0-only
URL:            https://github.com/sandroleid/RedScan
# Self-contained .NET: keine automatischen Abhängigkeiten aus den mitgelieferten Bibliotheken ableiten
AutoReqProv:    no
Requires:       gtk4 >= 4.12
Requires:       libadwaita >= 1.4
Requires:       libicu
Requires:       openssl-libs
Requires:       iputils
Requires:       hicolor-icon-theme
Requires:       librsvg2

%description
RedScan findet alle Geräte im lokalen Netz und sammelt so viele Informationen
wie möglich: Hersteller, Namen, Modell, Betriebssystem, offene Ports, Dienste,
Webseiten und Zertifikate. Mit Verlauf, Wake-on-LAN, Export als JSON/CSV und
Hell-/Dunkelmodus. Oberfläche mit GTK 4 und libadwaita.

%install
mkdir -p %{buildroot}
cp -a %{_stagedir}/. %{buildroot}/

%files
%license /usr/share/licenses/redscan/LICENSE
/usr/bin/redscan
/usr/lib/redscan/
/usr/share/applications/io.github.sandroleid.RedScan.desktop
/usr/share/metainfo/io.github.sandroleid.RedScan.metainfo.xml
/usr/share/icons/hicolor/*/apps/io.github.sandroleid.RedScan.png

%changelog
* Mon Dec 07 2026 sandroleid - 1.0.0-1
- Erste Linux-Version (GTK 4 / libadwaita)
