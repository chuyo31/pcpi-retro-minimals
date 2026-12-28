using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCPI_Minimalist
{
    // Estructura para definir cada tema de color de la consola
    public class ColorTheme
    {
        public string Name { get; set; }
        public Color Background { get; set; }
        public Color Foreground { get; set; }
        public Color Accent { get; set; }
        public Color Border { get; set; }
        public Color ButtonBg { get; set; }
    }

    // Estructura para los programas
    public class SoftwareItem
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Command { get; set; }
        public bool IsChecked { get; set; }

        // La CheckedListBox muestra esto como texto del elemento
        public override string ToString() => Name;
    }

    public class MainForm : Form
    {
        // Banner ASCII de la cabecera
        private const string BANNER =
@" ____   ____ ____ ___
|  _ \ / ___|  _ \_ _|
| |_) | |   | |_) | |
|  __/| |___|  __/| |
|_|    \____|_|  |___|";

        // Versión visible de la app. Cambiar aquí y en <Version> de PCPI.csproj (versión del .exe).
        private const string APP_VERSION = "0.0.8";
        private const string TAGLINE = "v" + APP_VERSION + "  ENGINE";
        private const string CREDIT = "hecho con ❤️ by_Chuyo31";

        // Fichero de preferencias (recuerda el tema/color de énfasis)
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCPI", "pcpi.cfg");

        // Categoría especial (módulo de drivers, no es una lista de software)
        private const string DRIVERS_BACKUP = "Drivers Backup";

        // Controles de interfaz
        private Panel headerPanel;
        private Label asciiLabel;
        private Label taglineLabel;
        private Label titleLabel;
        private Label creditLabel;
        private Label badgeLabel;
        private Label subtitleLabel;
        private Panel chipEstado;
        private Label lblEstadoCaption, lblEstadoValue;
        private Panel chipSeleccionados;
        private Label lblSelCaption, lblSelValue;
        private Panel panelCatBar;
        private CheckedListBox catListBox;
        private Panel panelDrivers;
        private Label lblDriversInfo;
        private Button btnDriversBackup, btnDriversRestore;
        private readonly List<Button> catButtons = new List<Button>();
        private readonly List<Button> driverButtons = new List<Button>();
        private string currentCategory;
        private readonly Font tabFont = new Font("Consolas", 7.5F, FontStyle.Bold);
        private RichTextBox logTextBox;
        private Button btnInstallAll;
        private Button btnSelectAll;
        private Button btnDeselectAll;
        private Button btnClearLog;
        private Panel themePanel;

        // Colores de estado (fijos, independientes del tema)
        private readonly Color statusIdleColor = Color.FromArgb(51, 255, 119);
        private readonly Color statusBusyColor = Color.FromArgb(255, 176, 0);
        private readonly Font chipFont = new Font("Consolas", 8.5F, FontStyle.Bold);

        // Lista de temas disponibles
        private List<ColorTheme> themes;
        private ColorTheme currentTheme;

        // Lista de programas (sin repetidos) y contenido de cada pestaña.
        // Un programa que sale en varias pestañas es el MISMO objeto en todas.
        private List<SoftwareItem> softwareList;
        private Dictionary<string, List<SoftwareItem>> categoryItems;

        public MainForm()
        {
            InitializeThemes();
            InitializeSoftwareList();
            InitializeComponentLayout();

            // Recupera preferencias de la última sesión (color de énfasis)
            string savedName = LoadSavedThemeName();
            ColorTheme start = themes.FirstOrDefault(t => t.Name.Equals(savedName, StringComparison.OrdinalIgnoreCase)) ?? themes[0];
            ApplyTheme(start);
        }

        private string LoadSavedThemeName()
        {
            try
            {
                if (File.Exists(ConfigPath))
                    foreach (var line in File.ReadAllLines(ConfigPath))
                        if (line.StartsWith("theme=", StringComparison.OrdinalIgnoreCase))
                            return line.Substring(6).Trim();
            }
            catch { }
            return null;
        }

        private void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                File.WriteAllText(ConfigPath, "theme=" + currentTheme.Name);
            }
            catch { }
        }

        private void InitializeThemes()
        {
            themes = new List<ColorTheme>
            {
                new ColorTheme { Name = "RED",    Background = Color.FromArgb(12, 12, 12), Foreground = Color.FromArgb(240, 240, 240), Accent = Color.FromArgb(255, 51, 51),  Border = Color.FromArgb(150, 0, 0),   ButtonBg = Color.FromArgb(30, 10, 10) },
                new ColorTheme { Name = "GREEN",  Background = Color.FromArgb(10, 15, 10), Foreground = Color.FromArgb(240, 240, 240), Accent = Color.FromArgb(51, 255, 119), Border = Color.FromArgb(0, 150, 50),   ButtonBg = Color.FromArgb(10, 30, 15) },
                new ColorTheme { Name = "AMBER",  Background = Color.FromArgb(15, 12, 8),  Foreground = Color.FromArgb(240, 240, 240), Accent = Color.FromArgb(255, 176, 0), Border = Color.FromArgb(180, 100, 0), ButtonBg = Color.FromArgb(35, 20, 5) },
                new ColorTheme { Name = "CYAN",   Background = Color.FromArgb(8, 14, 18),  Foreground = Color.FromArgb(240, 240, 240), Accent = Color.FromArgb(0, 229, 255),  Border = Color.FromArgb(0, 140, 180), ButtonBg = Color.FromArgb(5, 25, 35) },
                new ColorTheme { Name = "WHITE",  Background = Color.FromArgb(15, 15, 15), Foreground = Color.FromArgb(240, 240, 240), Accent = Color.FromArgb(220, 220, 220),Border = Color.FromArgb(100, 100, 100),ButtonBg = Color.FromArgb(35, 35, 35) }
            };

            currentTheme = themes[0]; // disponible antes del primer ApplyTheme()
        }

        // Orden y nombre de las pestañas
        private static readonly string[] CategoryOrder =
        {
            "Antivirus", "Navegadores", "Descompresores", "Ofimática", "IA",
            "Desarrollo", "Acceso Remoto",
            "Multimedia", "Editar Fotos", "Editar Videos", "Arte Digital", "Drivers", DRIVERS_BACKUP,
            "Streaming", "Gaming", "Música", "Chat"
        };

        // FileZilla no está en winget: su autor no permite que los gestores de paquetes descarguen de
        // sus servidores. Se usa el paquete de Chocolatey (última versión), que trae dentro el
        // instalador oficial, y solo se ejecuta si lleva la firma digital válida del autor.
        // Va entre comillas dobles en cmd.exe: no usar aquí comillas dobles ni el signo de porcentaje.
        // Devuelve los códigos de winget equivalentes para que el resto de PCPI los entienda.
        private static readonly string FileZillaCommand =
            "powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" +
            "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; " +
            "$keys='HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKLM:\\SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKCU:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*'; " +
            "if (Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -like 'FileZilla*' -and $_.DisplayName -notlike '*Server*' }) { exit " + unchecked((int)0x8A150061) + " }; " +
            "$code=1; $dir=Join-Path $env:TEMP ('PCPI_' + [guid]::NewGuid().ToString('N')); " +
            "try { " +
                "[void](New-Item -ItemType Directory $dir); $zip=Join-Path $dir 'filezilla.zip'; " +
                "[Net.ServicePointManager]::SecurityProtocol='Tls12'; " +
                "$code=" + unchecked((int)0x8A150008) + "; " +
                "Invoke-WebRequest 'https://community.chocolatey.org/api/v2/package/filezilla' -OutFile $zip -UseBasicParsing; " +
                "$code=1; Expand-Archive $zip (Join-Path $dir 'x'); " +
                "$exe=@(Get-ChildItem (Join-Path $dir 'x\\tools') -Filter 'FileZilla_*_win64-setup.exe'); " +
                "if ($exe.Count -ne 1) { throw 'El paquete no contiene el instalador esperado.' }; " +
                "$sig=Get-AuthenticodeSignature $exe[0].FullName; " +
                "if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notlike 'CN=Tim Kosse,*') { throw 'Firma digital no valida: instalacion cancelada por seguridad.' }; " +
                "$code=(Start-Process $exe[0].FullName -ArgumentList '/S' -Wait -PassThru).ExitCode " +
            "} catch { Write-Output $_.Exception.Message } " +
            "finally { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }; " +
            "exit $code\"";

        private void InitializeSoftwareList()
        {
            softwareList = new List<SoftwareItem>();
            categoryItems = CategoryOrder.ToDictionary(c => c, c => new List<SoftwareItem>());
            var byId = new Dictionary<string, SoftwareItem>(StringComparer.OrdinalIgnoreCase);

            // command: solo para programas que no están en winget; si no se indica, se usa winget.
            void Add(string cat, string name, string id, string desc, string command = null)
            {
                if (!byId.TryGetValue(id, out var item))
                {
                    item = new SoftwareItem
                    {
                        Name = name,
                        Description = desc,
                        // --disable-interactivity : nunca se queda esperando un [S/N] (PCPI no tiene consola);
                        //                           sin esto, un choque de hash del manifiesto -> -1978335215.
                        // --no-upgrade            : si el programa YA está instalado, no intenta actualizarlo
                        //                           (PCPI es un instalador post-formateo, no un actualizador);
                        //                           evita la ruta de "upgrade" que es la que suele fallar por hash.
                        Command = command ?? "winget install --id " + id +
                                  " -e --accept-source-agreements --accept-package-agreements" +
                                  " --disable-interactivity --no-upgrade"
                    };
                    byId.Add(id, item);
                    softwareList.Add(item);
                }
                categoryItems[cat].Add(item);
            }

            // ---- Antivirus ----
            Add("Antivirus", "Malwarebytes", "Malwarebytes.Malwarebytes", "Antimalware enfocado en limpiar virus, adware y PUPs que los antivirus tradicionales dejan pasar.");
            Add("Antivirus", "Avast Free Antivirus", "Avast.AvastFreeAntivirus", "Antivirus gratuito muy popular con protección en tiempo real, firewall básico y escaneo de redes Wi-Fi.");
            Add("Antivirus", "AVG AntiVirus Free", "AVG.AntiVirus", "Antivirus gratuito (hermano de Avast) con protección en tiempo real contra virus, ransomware y spyware.");
            Add("Antivirus", "Bitdefender Antivirus Free", "Bitdefender.Bitdefender", "Antivirus ligero con muy buena tasa de detección y bajo impacto en el rendimiento del equipo.");
            Add("Antivirus", "Kaspersky", "Kaspersky.Kaspersky", "Suite de seguridad con protección antivirus, antiphishing y control de aplicaciones.");
            Add("Antivirus", "AdwCleaner", "Malwarebytes.AdwCleaner", "Herramienta puntual (no residente) para eliminar adware, barras de herramientas y secuestradores del navegador.");
            Add("Antivirus", "ClamWin", "ClamWin.ClamWin", "Antivirus de código abierto basado en el motor ClamAV, pensado para escaneos bajo demanda.");
            Add("Antivirus", "Spybot Search & Destroy", "Safer-Networking.Spybot.3", "Herramienta clásica anti-spyware centrada en detectar rastreadores y software espía.");
            Add("Antivirus", "SUPERAntiSpyware", "SUPERAntiSpyware.SUPERAntiSpyware", "Escáner especializado en spyware, troyanos y malware que complementa al antivirus principal.");
            Add("Antivirus", "Avira Free Security", "Avira.Avira", "Antivirus gratuito con protección en tiempo real y herramientas extra de limpieza y privacidad.");
            Add("Antivirus", "ESET NOD32 Antivirus", "ESET.NOD32AntiVirus", "Antivirus ligero y rápido, muy valorado por su bajo consumo de recursos.");

            // ---- Navegadores ----
            Add("Navegadores", "Google Chrome", "Google.Chrome", "El navegador más usado del mundo; rápido, con gran soporte de extensiones y sincronización con tu cuenta de Google.");
            Add("Navegadores", "Mozilla Firefox", "Mozilla.Firefox", "Navegador de código abierto centrado en la privacidad, con buen bloqueo de rastreadores por defecto.");
            Add("Navegadores", "Brave", "Brave.Brave", "Navegador basado en Chromium con bloqueador de anuncios y rastreadores integrado desde el primer arranque.");
            Add("Navegadores", "Microsoft Edge", "Microsoft.Edge", "Navegador de Microsoft basado en Chromium, viene integrado en Windows con herramientas de productividad propias.");
            Add("Navegadores", "Opera", "Opera.Opera", "Navegador con VPN gratuita integrada, bloqueador de anuncios y barra lateral de mensajería.");
            Add("Navegadores", "Opera GX", "Opera.OperaGX", "Versión de Opera orientada a gamers, con limitador de uso de CPU/RAM y temas personalizables.");
            Add("Navegadores", "Vivaldi", "Vivaldi.Vivaldi", "Navegador muy personalizable basado en Chromium, pensado para usuarios avanzados.");
            Add("Navegadores", "Tor Browser", "TorProject.TorBrowser", "Navegador que enruta el tráfico por la red Tor para navegar con máximo anonimato.");
            Add("Navegadores", "LibreWolf", "LibreWolf.LibreWolf", "Fork de Firefox centrado en privacidad y seguridad, sin telemetría de Mozilla.");
            Add("Navegadores", "Ungoogled Chromium", "eloston.ungoogled-chromium", "Chromium sin los servicios y la telemetría de Google, para quien quiere el motor de Chrome sin Google.");

            // ---- Descompresores ----
            Add("Descompresores", "7-Zip", "7zip.7zip", "Compresor/descompresor gratuito y muy ligero, compatible con casi todos los formatos (ZIP, RAR, 7Z...).");
            Add("Descompresores", "WinRAR", "RARLab.WinRAR", "El clásico compresor de archivos, especializado en formato RAR además de ZIP y otros.");
            Add("Descompresores", "NanaZip", "M2Team.NanaZip", "Alternativa moderna a 7-Zip con interfaz adaptada a Windows 11 y buena integración con el explorador.");
            Add("Descompresores", "PeaZip", "Giorgiotani.Peazip", "Gestor de archivos comprimidos gratuito con soporte para gran cantidad de formatos.");
            Add("Descompresores", "Bandizip", "Bandisoft.Bandizip", "Compresor rápido y ligero con vista previa de archivos antes de extraer.");
            Add("Descompresores", "WinZip", "Corel.WinZip", "Uno de los compresores de archivos más antiguos y conocidos, con versión de pago y gratuita.");
            Add("Descompresores", "ExtractNow", "Nathan Moinvaziri.ExtractNow", "Herramienta sencilla para extraer varios archivos comprimidos a la vez en lote.");

            // ---- Ofimática ----
            Add("Ofimática", "LibreOffice", "TheDocumentFoundation.LibreOffice", "Suite ofimática gratuita y de código abierto, alternativa completa a Microsoft Office.");
            Add("Ofimática", "ONLYOFFICE Desktop Editors", "ONLYOFFICE.DesktopEditors", "Suite ofimática con muy buena compatibilidad de formato con Word, Excel y PowerPoint.");
            Add("Ofimática", "Apache OpenOffice", "Apache.OpenOffice", "Suite ofimática gratuita, predecesora de LibreOffice, con procesador de texto, hojas de cálculo y más.");
            Add("Ofimática", "WPS Office", "Kingsoft.WPSOffice", "Suite ofimática ligera con interfaz muy parecida a Microsoft Office.");
            Add("Ofimática", "Microsoft 365", "Microsoft.Office", "Instalador de Word, Excel, PowerPoint y el resto de Office (requiere suscripción/licencia).");
            Add("Ofimática", "Adobe Acrobat Reader", "Adobe.Acrobat.Reader.64-bit", "Lector de PDF estándar de Adobe, con firma y anotación básica de documentos.");
            Add("Ofimática", "Foxit PDF Reader", "Foxit.FoxitReader", "Lector de PDF rápido y ligero, alternativa a Adobe Reader.");
            Add("Ofimática", "SumatraPDF", "SumatraPDF.SumatraPDF", "Lector de PDF (y otros formatos como ePub o CBZ) minimalista y muy rápido de abrir.");
            Add("Ofimática", "PDF24 Creator", "PDF24.PDF24", "Herramienta para crear, unir, dividir y convertir archivos PDF.");
            Add("Ofimática", "Notion", "Notion.Notion", "App de notas, documentos y organización de proyectos todo en uno.");
            Add("Ofimática", "Obsidian", "Obsidian.Obsidian", "App de notas en Markdown enlazadas entre sí, muy usada para una segunda memoria o base de conocimiento.");
            Add("Ofimática", "WordCraft", "ArtCraft.WordCraft", "Procesador de texto de la suite ArtCraft (getartcraft.com), de código abierto y gratuito.");
            Add("Ofimática", "GridCraft", "ArtCraft.GridCraft", "Hoja de cálculo y análisis de datos de la suite ArtCraft, de código abierto y gratuita.");
            Add("Ofimática", "DeckCraft", "ArtCraft.DeckCraft", "Editor de presentaciones de la suite ArtCraft, de código abierto y gratuito.");
            Add("Ofimática", "PdfCraft", "ArtCraft.PdfCraft", "Editor y gestor de documentos PDF de la suite ArtCraft, de código abierto y gratuito.");

            // ---- IA ----
            Add("IA", "ChatGPT (Desktop)", "OpenAI.ChatGPT", "App de escritorio del asistente de IA ChatGPT de OpenAI.");
            Add("IA", "Claude (Desktop)", "Anthropic.Claude", "App de escritorio del asistente de IA Claude de Anthropic.");
            Add("IA", "Ollama", "Ollama.Ollama", "Herramienta para ejecutar modelos de IA (LLMs) de forma local en tu propio equipo, sin depender de la nube.");
            Add("IA", "LM Studio", "ElementLabs.LMStudio", "Interfaz gráfica para descargar y ejecutar modelos de lenguaje (LLMs) en local.");
            Add("IA", "GPT4All", "Nomic.GPT4All", "App para ejecutar chatbots de IA en local, sin conexión a internet ni cuenta en la nube.");
            Add("IA", "Jan", "Jan.Jan", "Alternativa de código abierto a ChatGPT que corre modelos de IA 100% en local.");
            Add("IA", "Msty", "Msty.Msty", "Cliente de chat con IA que permite usar modelos locales u online desde una misma interfaz.");
            Add("IA", "AnythingLLM", "Mintplex-Labs.AnythingLLM", "Plataforma para montar un chatbot de IA que responde preguntas sobre tus propios documentos.");
            Add("IA", "Cursor", "Anysphere.Cursor", "Editor de código basado en VS Code con un asistente de IA integrado para programar.");
            Add("IA", "Perplexity", "Perplexity.Perplexity", "App de escritorio del buscador con IA Perplexity, que responde con fuentes citadas.");

            // ---- Desarrollo ----
            Add("Desarrollo", "Visual Studio Code", "Microsoft.VisualStudioCode", "Editor de código gratuito de Microsoft, ligero y ampliable con miles de extensiones.");
            Add("Desarrollo", "Notepad++", "Notepad++.Notepad++", "Editor de texto y código muy ligero, con pestañas y resaltado de sintaxis; ideal como sustituto del Bloc de notas.");
            Add("Desarrollo", "Git", "Git.Git", "Sistema de control de versiones imprescindible para programar; incluye la consola Git Bash.");
            Add("Desarrollo", "GitHub Desktop", "GitHub.GitHubDesktop", "App oficial de GitHub para gestionar repositorios de forma visual, sin usar comandos.");
            Add("Desarrollo", "Docker Desktop", "Docker.DockerDesktop", "Plataforma para crear y ejecutar contenedores en local (necesita WSL 2 o Hyper-V).");
            Add("Desarrollo", "Podman Desktop", "RedHat.Podman-Desktop", "Alternativa gratuita y de código abierto a Docker Desktop para gestionar contenedores.");
            Add("Desarrollo", "Cursor", "Anysphere.Cursor", "Editor de código basado en VS Code con un asistente de IA integrado para programar.");
            Add("Desarrollo", "VSCodium", "VSCodium.VSCodium", "Versión de VS Code de código abierto, sin la telemetría ni la marca de Microsoft.");
            Add("Desarrollo", "Sublime Text", "SublimeHQ.SublimeText.4", "Editor de código muy rápido y pulido; de pago, con prueba gratuita sin límite de tiempo.");
            Add("Desarrollo", "TortoiseGit", "TortoiseGit.TortoiseGit", "Integra Git en el menú contextual del Explorador de Windows (requiere tener Git instalado).");
            Add("Desarrollo", "GitHub CLI", "GitHub.cli", "Herramienta oficial de GitHub para gestionar repositorios, issues y pull requests desde la terminal.");
            Add("Desarrollo", "Windows Terminal", "Microsoft.WindowsTerminal", "Terminal moderna de Microsoft con pestañas para PowerShell, CMD y WSL.");
            Add("Desarrollo", "Python 3.13", "Python.Python.3.13", "Lenguaje de programación muy popular para scripts, datos, IA y automatización.");
            Add("Desarrollo", "Node.js (LTS)", "OpenJS.NodeJS.LTS", "Entorno para ejecutar JavaScript fuera del navegador, en su versión de soporte prolongado; incluye npm.");
            Add("Desarrollo", "Postman", "Postman.Postman", "Herramienta para probar y documentar APIs de forma visual.");
            Add("Desarrollo", "DBeaver Community", "DBeaver.DBeaver.Community", "Cliente gratuito para gestionar bases de datos (MySQL, PostgreSQL, SQLite, SQL Server...).");

            // ---- Acceso Remoto (escritorio remoto, VPN, SSH y transferencia de archivos) ----
            // RustDesk no está en winget (comprobado dic-2026).
            Add("Acceso Remoto", "AnyDesk", "AnyDesk.AnyDesk", "Escritorio remoto ligero y rápido para controlar o dar soporte a otros equipos.");
            Add("Acceso Remoto", "TeamViewer", "TeamViewer.TeamViewer", "Control remoto y asistencia a distancia muy conocido, gratuito para uso personal.");
            Add("Acceso Remoto", "RealVNC Viewer", "RealVNC.VNCViewer", "Cliente para conectarse y controlar equipos remotos con servidor VNC.");
            Add("Acceso Remoto", "Parsec", "Parsec.Parsec", "Herramienta de streaming de baja latencia para jugar en remoto o compartir partidas con amigos.");
            Add("Acceso Remoto", "Tailscale", "Tailscale.Tailscale", "VPN en malla basada en WireGuard que conecta tus equipos entre sí de forma segura y casi sin configuración.");
            Add("Acceso Remoto", "ZeroTier One", "ZeroTier.ZeroTierOne", "Crea redes virtuales privadas para conectar equipos distantes como si estuvieran en la misma red local.");
            Add("Acceso Remoto", "WireGuard", "WireGuard.WireGuard", "Cliente oficial de la VPN WireGuard, moderna, rápida y de código abierto.");
            Add("Acceso Remoto", "FileZilla", "filezilla", "Cliente FTP, FTPS y SFTP gratuito y de código abierto, el más conocido para subir archivos a servidores.", FileZillaCommand);
            Add("Acceso Remoto", "WinSCP", "WinSCP.WinSCP", "Cliente gratuito de SFTP, FTP y SCP para transferir archivos con servidores; alternativa a FileZilla.");
            Add("Acceso Remoto", "Cyberduck", "Iterate.Cyberduck", "Cliente de código abierto para FTP, SFTP y almacenamiento en la nube (S3, Google Drive, Dropbox...).");
            Add("Acceso Remoto", "PuTTY", "PuTTY.PuTTY", "Cliente SSH y Telnet clásico y muy ligero para conectarse a servidores.");
            Add("Acceso Remoto", "MobaXterm", "Mobatek.MobaXterm", "Terminal todo en uno con SSH, SFTP, RDP, VNC y servidor X11 integrado.");

            // ---- Multimedia ----
            Add("Multimedia", "VLC Media Player", "VideoLAN.VLC", "Reproductor multimedia universal que abre prácticamente cualquier formato de vídeo o audio sin codecs extra.");
            Add("Multimedia", "MPC-HC", "clsid2.mpc-hc", "Reproductor de vídeo ligero para Windows, muy usado junto a packs de codecs.");
            Add("Multimedia", "K-Lite Codec Pack", "CodecGuide.K-LiteCodecPack.Standard", "Paquete de codecs que permite reproducir casi cualquier formato de vídeo/audio en reproductores de Windows.");
            Add("Multimedia", "OBS Studio", "OBSProject.OBSStudio", "Software gratuito de grabación y retransmisión en directo (streaming), muy usado para Twitch/YouTube.");
            Add("Multimedia", "Audacity", "Audacity.Audacity", "Editor de audio gratuito y de código abierto para grabar y editar sonido.");
            Add("Multimedia", "HandBrake", "HandBrake.HandBrake", "Conversor de vídeo gratuito para cambiar formato, comprimir o adaptar vídeos a otros dispositivos.");
            Add("Multimedia", "GIMP", "GIMP.GIMP", "Editor de imágenes de código abierto, la alternativa gratuita más completa a Photoshop.");
            Add("Multimedia", "Krita", "KDE.Krita", "Programa de dibujo y pintura digital gratuito, muy usado por ilustradores y artistas de cómic/concept art.");
            Add("Multimedia", "Inkscape", "Inkscape.Inkscape", "Editor de gráficos vectoriales gratuito, alternativa a Adobe Illustrator.");
            Add("Multimedia", "paint.net", "dotPDN.paintdotnet", "Editor de imágenes sencillo para Windows, a medio camino entre Paint y Photoshop.");
            Add("Multimedia", "IrfanView", "IrfanSkiljan.IrfanView", "Visor de imágenes muy ligero y rápido, con conversión básica por lotes.");
            Add("Multimedia", "Blender", "BlenderFoundation.Blender", "Software gratuito de modelado, animación y renderizado 3D de nivel profesional.");
            Add("Multimedia", "Kdenlive", "KDE.Kdenlive", "Editor de vídeo gratuito y de código abierto, con funciones de nivel semiprofesional.");
            Add("Multimedia", "Shotcut", "Meltytech.Shotcut", "Editor de vídeo gratuito multiplataforma, sencillo de usar para montajes básicos.");
            Add("Multimedia", "ShareX", "ShareX.ShareX", "Herramienta gratuita de capturas de pantalla y grabación con subida automática a la nube.");
            Add("Multimedia", "Greenshot", "Greenshot.Greenshot", "Herramienta ligera de capturas de pantalla con anotaciones rápidas.");
            Add("Multimedia", "SoundCraft", "ArtCraft.SoundCraft", "Estación de audio digital (DAW) de la suite ArtCraft para grabar y mezclar sonido, de código abierto y gratuita.");

            // ---- Editar Fotos ----
            Add("Editar Fotos", "GIMP", "GIMP.GIMP", "Editor de imágenes de código abierto, la alternativa gratuita más completa a Photoshop.");
            Add("Editar Fotos", "Krita", "KDE.Krita", "Programa de dibujo y pintura digital gratuito, muy usado por ilustradores y artistas de cómic/concept art.");
            Add("Editar Fotos", "paint.net", "dotPDN.paintdotnet", "Editor de imágenes sencillo para Windows, a medio camino entre Paint y Photoshop.");
            Add("Editar Fotos", "darktable", "darktable.darktable", "Revelador de fotos RAW gratuito, pensado para fotógrafos como alternativa a Adobe Lightroom.");
            Add("Editar Fotos", "RawTherapee", "RawTherapee.RawTherapee", "Revelador de RAW gratuito con control muy fino sobre exposición, color y detalle.");
            Add("Editar Fotos", "XnView MP", "XnSoft.XnViewMP", "Visor y organizador de imágenes con soporte para cientos de formatos y edición básica.");
            Add("Editar Fotos", "Inkscape", "Inkscape.Inkscape", "Editor de gráficos vectoriales gratuito, alternativa a Adobe Illustrator.");
            Add("Editar Fotos", "PhotoScape X", "PhotoScape.PhotoScapeX", "Editor de fotos todo en uno con retoque, collage, filtros y conversión por lotes.");
            Add("Editar Fotos", "Adobe Creative Cloud", "Adobe.CreativeCloud", "Instalador/gestor de las apps de Adobe (Photoshop, Illustrator, Premiere...), requiere suscripción.");
            Add("Editar Fotos", "LightCraft", "ArtCraft.LightCraft", "Organizador y revelador de fotos RAW de la suite ArtCraft, alternativa a Lightroom, de código abierto y gratuito.");
            Add("Editar Fotos", "PhotoCraft", "ArtCraft.PhotoCraft", "Editor de imágenes de la suite ArtCraft, pensado como alternativa directa a Photoshop; de código abierto y gratuito.");

            // ---- Arte Digital ----
            // Apps sueltas de la suite Craft (https://getartcraft.com/), cada una
            // seleccionable por separado, sin forzar a instalar toda la suite.
            Add("Arte Digital", "Krita", "KDE.Krita", "Programa de dibujo y pintura digital gratuito, muy usado por ilustradores y artistas de cómic/concept art.");
            Add("Arte Digital", "GIMP", "GIMP.GIMP", "Editor de imágenes de código abierto, la alternativa gratuita más completa a Photoshop.");
            Add("Arte Digital", "Inkscape", "Inkscape.Inkscape", "Editor de gráficos vectoriales gratuito, alternativa a Adobe Illustrator.");
            Add("Arte Digital", "Blender", "BlenderFoundation.Blender", "Software gratuito de modelado, animación y renderizado 3D de nivel profesional.");
            Add("Arte Digital", "VectorCraft", "ArtCraft.VectorCraft", "Editor de ilustración vectorial de la suite ArtCraft, alternativa a Illustrator; de código abierto y gratuito.");
            Add("Arte Digital", "TextureCraft", "ArtCraft.TextureCraft", "Programa de pintura de texturas 3D de la suite ArtCraft, útil para modelado y videojuegos; de código abierto y gratuito.");
            Add("Arte Digital", "MaterialCraft", "ArtCraft.MaterialCraft", "Editor de materiales procedurales de la suite ArtCraft, para crear texturas realistas de forma no destructiva; de código abierto y gratuito.");
            Add("Arte Digital", "FigCraft", "ArtCraft.FigCraft", "Herramienta de diseño de interfaces y prototipado de la suite ArtCraft, alternativa a Figma; de código abierto y gratuita.");

            // ---- Editar Videos ----
            Add("Editar Videos", "DaVinci Resolve", "BlackmagicDesign.DaVinciResolve", "Editor de vídeo profesional gratuito con potente corrección de color, usado también en producciones de cine.");
            Add("Editar Videos", "Shotcut", "Meltytech.Shotcut", "Editor de vídeo gratuito multiplataforma, sencillo de usar para montajes básicos.");
            Add("Editar Videos", "Kdenlive", "KDE.Kdenlive", "Editor de vídeo gratuito y de código abierto, con funciones de nivel semiprofesional.");
            Add("Editar Videos", "FilmCraft", "ArtCraft.FilmCraft", "Editor de vídeo de la suite ArtCraft, de código abierto y gratuito.");
            Add("Editar Videos", "EffectCraft", "ArtCraft.EffectCraft", "Herramienta de gráficos en movimiento y efectos visuales (VFX) de la suite ArtCraft; de código abierto y gratuita.");
            Add("Editar Videos", "OpenShot", "OpenShot.OpenShot", "Editor de vídeo gratuito y fácil de usar, pensado para quien empieza a editar.");
            Add("Editar Videos", "Avidemux", "Avidemux.Avidemux", "Editor de vídeo sencillo pensado para cortar, filtrar y recodificar vídeos rápidamente.");
            Add("Editar Videos", "LosslessCut", "mifi.lossless-cut", "Herramienta para cortar vídeos sin recodificar, por lo que el proceso es casi instantáneo y sin pérdida de calidad.");
            Add("Editar Videos", "HandBrake", "HandBrake.HandBrake", "Conversor de vídeo gratuito para cambiar formato, comprimir o adaptar vídeos a otros dispositivos.");
            Add("Editar Videos", "CapCut", "Bytedance.CapCut", "Editor de vídeo gratuito muy popular en redes sociales, fácil de usar y con muchos efectos listos.");
            Add("Editar Videos", "OBS Studio", "OBSProject.OBSStudio", "Software gratuito de grabación y retransmisión en directo (streaming), muy usado para Twitch/YouTube.");

            // ---- Drivers (aplicaciones) ----
            Add("Drivers", "Intel Driver & Support Assistant", "Intel.IntelDriverAndSupportAssistant", "Herramienta oficial de Intel que detecta y actualiza automáticamente los drivers de tu hardware Intel.");
            Add("Drivers", "NVIDIA App", "Nvidia.NvidiaApp", "App oficial de NVIDIA para actualizar drivers de tarjeta gráfica y ajustar opciones de juego.");
            Add("Drivers", "NVIDIA GeForce Experience", "Nvidia.GeForceExperience", "Software clásico de NVIDIA para drivers, optimización de juegos y grabación con ShadowPlay.");
            Add("Drivers", "Display Driver Uninstaller (DDU)", "Wagnardsoft.DisplayDriverUninstaller", "Herramienta para desinstalar por completo drivers de tarjeta gráfica antes de instalar otros limpios.");
            Add("Drivers", "Snappy Driver Installer Origin", "GlennDelahoy.SnappyDriverInstallerOrigin", "Instalador masivo de drivers que detecta y actualiza el hardware del equipo de forma offline.");
            Add("Drivers", "CPU-Z", "CPUID.CPU-Z", "Herramienta gratuita que muestra información detallada del procesador, placa base y memoria RAM.");
            Add("Drivers", "GPU-Z", "TechPowerUp.GPU-Z", "Herramienta gratuita que muestra información detallada de la tarjeta gráfica.");
            Add("Drivers", "HWMonitor", "CPUID.HWMonitor", "Monitoriza en tiempo real temperaturas, voltajes y velocidades de ventiladores del PC.");
            Add("Drivers", "HWiNFO", "REALiX.HWiNFO", "Herramienta muy completa de diagnóstico y monitorización de todos los componentes del equipo.");
            Add("Drivers", "CrystalDiskInfo", "CrystalDewWorld.CrystalDiskInfo", "Comprueba el estado de salud (S.M.A.R.T.) de discos duros y SSD.");
            Add("Drivers", "MSI Afterburner", "Guru3D.Afterburner", "Herramienta de overclock y monitorización de tarjeta gráfica, compatible con casi cualquier marca.");

            // ---- Streaming ----
            Add("Streaming", "Netflix", "Netflix.Netflix", "App de escritorio del servicio de streaming de series y películas Netflix.");
            Add("Streaming", "Prime Video", "Amazon.PrimeVideo", "App de escritorio del servicio de streaming de Amazon.");
            Add("Streaming", "Disney+", "Disney.DisneyPlus", "App de escritorio del servicio de streaming de Disney, Pixar, Marvel y Star Wars.");
            Add("Streaming", "Twitch", "Twitch.Twitch", "App de escritorio para ver directos de videojuegos y otros contenidos en Twitch.");
            Add("Streaming", "Plex", "Plex.Plex", "Organiza y reproduce tu propia biblioteca de vídeos/música, también en streaming desde tu servidor.");
            Add("Streaming", "Jellyfin Media Player", "Jellyfin.JellyfinMediaPlayer", "Cliente para Jellyfin, un servidor multimedia personal de código abierto (alternativa a Plex).");
            Add("Streaming", "Kodi", "XBMCFoundation.Kodi", "Centro multimedia gratuito para organizar y reproducir toda tu colección de vídeo, música y fotos.");
            Add("Streaming", "Stremio", "Stremio.Stremio", "Centro multimedia que organiza series, películas y canales desde distintas fuentes y add-ons.");
            Add("Streaming", "Streamlabs", "Streamlabs.Streamlabs", "Software de streaming y grabación con overlays y alertas listas para usar en directos.");

            // ---- Gaming ----
            Add("Gaming", "Steam", "Valve.Steam", "La tienda y plataforma de videojuegos para PC más grande y usada del mundo.");
            Add("Gaming", "Epic Games Launcher", "EpicGames.EpicGamesLauncher", "Tienda de videojuegos de Epic Games, conocida por sus juegos gratis semanales.");
            Add("Gaming", "EA app", "ElectronicArts.EADesktop", "Launcher oficial de Electronic Arts para jugar a títulos como FIFA/EA Sports FC, Battlefield o Los Sims.");
            Add("Gaming", "Ubisoft Connect", "Ubisoft.Connect", "Launcher oficial de Ubisoft para juegos como Assassin's Creed o Far Cry.");
            Add("Gaming", "GOG Galaxy", "GOG.Galaxy", "Launcher de GOG, tienda especializada en juegos sin DRM.");
            Add("Gaming", "Battle.net", "Blizzard.BattleNet", "Launcher oficial de Blizzard para juegos como World of Warcraft, Overwatch 2 o Diablo.");
            Add("Gaming", "Rockstar Games Launcher", "RockstarGames.RockstarGamesLauncher", "Launcher oficial de Rockstar para juegos como GTA V o Red Dead Redemption 2.");
            Add("Gaming", "itch.io", "ItchIo.Itch", "Launcher de itch.io, plataforma centrada en juegos indie y de desarrolladores independientes.");
            Add("Gaming", "Playnite", "Playnite.Playnite", "Gestor de biblioteca de videojuegos que unifica Steam, Epic, GOG y otras tiendas en una sola interfaz.");
            Add("Gaming", "Heroic Games Launcher", "HeroicGamesLauncher.HeroicGamesLauncher", "Launcher de código abierto para jugar títulos de Epic Games y GOG sin usar sus launchers oficiales.");
            Add("Gaming", "Parsec", "Parsec.Parsec", "Herramienta de streaming de baja latencia para jugar en remoto o compartir partidas con amigos.");
            Add("Gaming", "Minecraft Launcher", "Mojang.MinecraftLauncher", "Launcher oficial para jugar a Minecraft.");
            Add("Gaming", "Amazon Games", "Amazon.Games", "Launcher de Amazon Games, incluye los juegos gratis mensuales de Prime Gaming.");

            // ---- Música ----
            Add("Música", "Spotify", "Spotify.Spotify", "Servicio de streaming de música más popular, con listas de reproducción y podcasts.");
            Add("Música", "iTunes", "Apple.iTunes", "Reproductor y gestor de música de Apple, necesario para sincronizar con iPhone/iPod en Windows.");
            Add("Música", "TIDAL", "TIDAL.TIDAL", "Servicio de streaming de música centrado en alta fidelidad (calidad de audio sin pérdida).");
            Add("Música", "Deezer", "Deezer.Deezer", "Servicio de streaming de música con catálogo amplio y listas personalizadas.");
            Add("Música", "YouTube Music", "th-ch.YouTubeMusic", "Cliente de escritorio no oficial para usar YouTube Music como una app nativa.");
            Add("Música", "AIMP", "AIMP.AIMP", "Reproductor de música ligero con ecualizador avanzado, alternativa clásica a Winamp.");
            Add("Música", "foobar2000", "PeterPawlowski.foobar2000", "Reproductor de música muy personalizable y ligero, popular entre audiófilos.");
            Add("Música", "MusicBee", "MusicBee.MusicBee", "Reproductor y organizador de música local con gestión avanzada de etiquetas y biblioteca.");
            Add("Música", "Winamp", "Winamp.Winamp", "El histórico reproductor de música de los 2000, de vuelta con soporte moderno.");
            Add("Música", "MusicBrainz Picard", "MetaBrainz.Picard", "Herramienta para identificar y corregir automáticamente las etiquetas (metadatos) de tu música.");

            // ---- Chat ----
            Add("Chat", "WhatsApp", "WhatsApp.WhatsApp", "App de escritorio de WhatsApp para chatear y hacer videollamadas vinculada a tu móvil.");
            Add("Chat", "Telegram Desktop", "Telegram.TelegramDesktop", "App de escritorio de Telegram, mensajería rápida con canales y grupos grandes.");
            Add("Chat", "Discord", "Discord.Discord", "App de chat de voz, vídeo y texto muy usada por comunidades de gaming y otros grupos.");
            Add("Chat", "Signal", "OpenWhisperSystems.Signal", "App de mensajería centrada en la privacidad, con cifrado de extremo a extremo por defecto.");
            Add("Chat", "Slack", "SlackTechnologies.Slack", "Plataforma de comunicación para equipos de trabajo, organizada por canales.");
            Add("Chat", "Microsoft Teams", "Microsoft.Teams", "Plataforma de videollamadas y chat de Microsoft, integrada con Office 365.");
            Add("Chat", "Zoom", "Zoom.Zoom", "App de videollamadas muy usada para reuniones y clases online.");
            Add("Chat", "Skype", "Microsoft.Skype", "Clásica app de videollamadas y mensajería de Microsoft.");
            Add("Chat", "Element", "Element.Element", "Cliente de mensajería para el protocolo descentralizado y cifrado Matrix.");
            Add("Chat", "Mozilla Thunderbird", "Mozilla.Thunderbird", "Cliente de correo electrónico gratuito y de código abierto, de los creadores de Firefox.");
            Add("Chat", "Viber", "Viber.Viber", "App de mensajería y llamadas gratuitas muy popular en algunos países de Europa del Este.");
            Add("Chat", "LINE", "LINE.LINE", "App de mensajería muy popular en Japón y el sudeste asiático.");
        }

        private void InitializeComponentLayout()
        {
            // Ventana Principal
            this.AutoScaleMode = AutoScaleMode.None;   // layout a coordenadas fijas
            this.Text = "PCPI Retro Minimals v" + APP_VERSION + " - Standalone System Installer";
            this.Size = new Size(904, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Icon = SystemIcons.Application;

            // ================= CABECERA =================
            headerPanel = new Panel { Location = new Point(14, 10), Size = new Size(872, 152) };

            asciiLabel = new Label
            {
                Text = BANNER,
                Font = new Font("Consolas", 9F, FontStyle.Bold),
                Location = new Point(0, 0),
                AutoSize = true
            };

            // "v2.0 ENGINE" pequeño, junto al final del banner
            taglineLabel = new Label
            {
                Text = TAGLINE,
                Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                Location = new Point(168, 56),
                AutoSize = true
            };

            // "Retro Minimals" alargado para que cuadre con el ancho del banner PCPI
            titleLabel = new Label
            {
                Text = "Retro Minimals",
                Font = new Font("Consolas", 13F, FontStyle.Bold),
                Location = new Point(3, 72),
                AutoSize = true
            };

            // Ajusta el tamaño de "Retro Minimals" al ancho exacto del banner "PCPI"
            int bannerW = asciiLabel.PreferredSize.Width;
            for (float fs = 9F; fs <= 26F; fs += 0.5F)
            {
                var f = new Font("Consolas", fs, FontStyle.Bold);
                if (TextRenderer.MeasureText(titleLabel.Text, f).Width <= bannerW)
                {
                    titleLabel.Font.Dispose();
                    titleLabel.Font = f;
                }
                else { f.Dispose(); break; }
            }

            // Crédito debajo de "Retro Minimals", un poco más grande
            creditLabel = new Label
            {
                Text = CREDIT,
                Font = new Font("Segoe UI Emoji", 10F, FontStyle.Bold),
                Location = new Point(5, titleLabel.Location.Y + titleLabel.PreferredSize.Height + 2),
                AutoSize = true
            };

            badgeLabel = new Label
            {
                Text = "STANDALONE" + Environment.NewLine + "LIGHTWEIGHT",
                Font = new Font("Consolas", 8.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.None,
                AutoSize = false,
                Size = new Size(150, 42),
                Location = new Point(300, 80)
            };
            badgeLabel.Paint += (s, e) =>
            {
                var r = badgeLabel.ClientRectangle;
                r.Width -= 1; r.Height -= 1;
                using (var pen = new Pen(currentTheme.Accent))
                    e.Graphics.DrawRectangle(pen, r);
            };

            subtitleLabel = new Label
            {
                Text = "Plataforma de instalación de paquetes sin dependencias pesadas. Modo nativo de bajo consumo.",
                Font = new Font("Consolas", 9F, FontStyle.Regular),
                Location = new Point(2, 124),
                AutoSize = false,
                Size = new Size(470, 34)
            };

            // Chips de estado (derecha, arriba)
            chipEstado = MakeChip(new Point(470, 4), 188, "ESTADO: ", out lblEstadoCaption, out lblEstadoValue, "EN ESPERA");
            chipSeleccionados = MakeChip(new Point(672, 4), 200, "SELECCIONADOS: ", out lblSelCaption, out lblSelValue, "0 / " + softwareList.Count);

            // Botones de tema (derecha, abajo)
            themePanel = new Panel { Location = new Point(470, 42), Size = new Size(400, 32) };
            int btnX = 0;
            foreach (var t in themes)
            {
                Button btnTheme = new Button
                {
                    Text = t.Name,
                    Font = new Font("Consolas", 8F, FontStyle.Bold),
                    Size = new Size(54, 26),
                    Location = new Point(btnX, 3),
                    FlatStyle = FlatStyle.Flat,
                    Tag = t,
                    Cursor = Cursors.Hand
                };
                btnTheme.Click += (s, e) => ApplyTheme((ColorTheme)((Button)s).Tag);
                themePanel.Controls.Add(btnTheme);
                btnX += 58;
            }

            headerPanel.Controls.Add(asciiLabel);
            headerPanel.Controls.Add(taglineLabel);
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(creditLabel);
            headerPanel.Controls.Add(badgeLabel);
            headerPanel.Controls.Add(subtitleLabel);
            headerPanel.Controls.Add(chipEstado);
            headerPanel.Controls.Add(chipSeleccionados);
            headerPanel.Controls.Add(themePanel);

            // ============ BARRA DE CATEGORÍAS (pestañas propias) ============
            panelCatBar = new Panel { Location = new Point(15, 172), Size = new Size(872, 50) };
            int cols = 9, cbW = 95, cbH = 22, gap = 2;   // 2 filas: caben hasta 18 pestañas
            for (int i = 0; i < CategoryOrder.Length; i++)
            {
                string cat = CategoryOrder[i];
                var cb = new Button
                {
                    Text = cat.ToUpperInvariant(),
                    Tag = cat,
                    Font = tabFont,
                    Size = new Size(cbW, cbH),
                    Location = new Point((i % cols) * (cbW + gap), (i / cols) * (cbH + gap)),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                cb.FlatAppearance.BorderSize = 1;
                cb.Click += (s, e) => SelectCategory((string)((Button)s).Tag);
                catButtons.Add(cb);
                panelCatBar.Controls.Add(cb);
            }

            // Lista de software (categorías normales)
            catListBox = new CheckedListBox
            {
                Location = new Point(15, 226),
                Size = new Size(872, 208),
                Font = new Font("Consolas", 10, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true,
                IntegralHeight = false
            };
            catListBox.ItemCheck += (s, e) =>
            {
                if (catListBox.Items[e.Index] is SoftwareItem it)
                {
                    bool marcado = e.NewValue == CheckState.Checked;
                    it.IsChecked = marcado;
                    BeginInvoke((Action)(() =>
                    {
                        logTextBox.Clear();
                        if (marcado) AppendLog(it.Name + ": " + it.Description);
                    }));
                }
                BeginInvoke((Action)UpdateSelectedCount);
            };

            // Módulo COPIAR / RESTAURAR DRIVERS (mismo hueco, oculto por defecto)
            panelDrivers = new Panel
            {
                Location = new Point(15, 226),
                Size = new Size(872, 208),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };
            lblDriversInfo = new Label
            {
                Location = new Point(14, 12),
                Size = new Size(842, 92),
                Font = new Font("Consolas", 9F, FontStyle.Regular),
                Text =
                    "MODULO COPIAR / RESTAURAR DRIVERS  —  gestion de controladores para formateo" + Environment.NewLine + Environment.NewLine +
                    "1) COPIAR : exporta TODOS los controladores de este equipo a la carpeta" + Environment.NewLine +
                    "            'PCPI_Drivers_Backup' del Escritorio (DISM). Llevala en un pendrive USB." + Environment.NewLine +
                    "2) RESTAURAR : elige la carpeta de backup (Escritorio o USB) e instala en masa" + Environment.NewLine +
                    "            todos los .inf con PNPUTIL.   >> Ejecuta PCPI como administrador <<"
            };
            btnDriversBackup = new Button
            {
                Text = "[ COPIAR / EXPORTAR DRIVERS DE ESTE EQUIPO ]",
                Location = new Point(14, 118),
                Size = new Size(600, 36),
                Font = new Font("Consolas", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDriversBackup.FlatAppearance.BorderSize = 1;
            btnDriversBackup.Click += async (s, e) => await BackupDriversAsync();

            btnDriversRestore = new Button
            {
                Text = "[ RESTAURAR DRIVERS DESDE CARPETA ]",
                Location = new Point(14, 160),
                Size = new Size(600, 36),
                Font = new Font("Consolas", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDriversRestore.FlatAppearance.BorderSize = 1;
            btnDriversRestore.Click += async (s, e) => await RestoreDriversAsync();

            driverButtons.Add(btnDriversBackup);
            driverButtons.Add(btnDriversRestore);
            panelDrivers.Controls.Add(lblDriversInfo);
            panelDrivers.Controls.Add(btnDriversBackup);
            panelDrivers.Controls.Add(btnDriversRestore);

            // ================= ACCIONES =================
            btnSelectAll = CreateButton("[ X ] MARCAR PESTAÑA", new Point(15, 444), new Size(190, 35), (s, e) => CheckCurrentTab());
            btnDeselectAll = CreateButton("[   ] DESMARCAR TODOS", new Point(215, 444), new Size(205, 35), (s, e) => UncheckAll());
            btnClearLog = CreateButton("[ LIMPIAR ]", new Point(430, 444), new Size(120, 35), (s, e) => { logTextBox.Clear(); AppendLog("CONSOLA LIMPIADA."); });
            btnInstallAll = CreateButton(">>> INSTALAR SELECCIONADOS <<<", new Point(562, 444), new Size(325, 35), async (s, e) => await StartInstallationProcess());

            // ================= LOG =================
            logTextBox = new RichTextBox
            {
                Location = new Point(15, 489),
                Size = new Size(872, 182),
                Font = new Font("Consolas", 9, FontStyle.Regular),
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle
            };

            this.Controls.Add(headerPanel);
            this.Controls.Add(panelCatBar);
            this.Controls.Add(catListBox);
            this.Controls.Add(panelDrivers);
            this.Controls.Add(btnSelectAll);
            this.Controls.Add(btnDeselectAll);
            this.Controls.Add(btnClearLog);
            this.Controls.Add(btnInstallAll);
            this.Controls.Add(logTextBox);

            SelectCategory(CategoryOrder[0]);
            AppendLog("SISTEMA LISTO. SELECCIONA LOS PROGRAMAS Y PRESIONA INSTALAR.");
            UpdateSelectedCount();
        }

        private void SelectCategory(string cat)
        {
            currentCategory = cat;
            bool special = cat == DRIVERS_BACKUP;

            catListBox.Visible = !special;
            panelDrivers.Visible = special;

            if (!special)
            {
                catListBox.BeginUpdate();
                catListBox.Items.Clear();
                foreach (var it in categoryItems[cat])
                    catListBox.Items.Add(it, it.IsChecked);
                catListBox.EndUpdate();
            }

            foreach (var b in catButtons)
            {
                bool on = (string)b.Tag == cat;
                b.BackColor = on ? currentTheme.Accent : currentTheme.ButtonBg;
                b.ForeColor = on ? currentTheme.Background : currentTheme.Accent;
                b.FlatAppearance.BorderColor = currentTheme.Border;
            }
        }

        private Panel MakeChip(Point loc, int width, string caption, out Label capLbl, out Label valLbl, string value)
        {
            var chip = new Panel
            {
                Location = loc,
                Size = new Size(width, 28),
                BorderStyle = BorderStyle.None
            };
            var cap = new Label { Text = caption, Font = chipFont, Location = new Point(7, 6), AutoSize = true };
            int capW = TextRenderer.MeasureText(caption, chipFont).Width;
            var val = new Label { Text = value, Font = chipFont, Location = new Point(3 + capW, 6), AutoSize = true };
            chip.Controls.Add(cap);
            chip.Controls.Add(val);
            chip.Paint += (s, e) =>
            {
                var r = chip.ClientRectangle;
                r.Width -= 1; r.Height -= 1;
                using (var pen = new Pen(currentTheme.Border))
                    e.Graphics.DrawRectangle(pen, r);
            };
            capLbl = cap;
            valLbl = val;
            return chip;
        }

        private void UpdateSelectedCount()
        {
            if (lblSelValue == null) return;
            lblSelValue.Text = softwareList.Count(i => i.IsChecked) + " / " + softwareList.Count;
        }

        private void SetEngineStatus(string text, bool busy)
        {
            if (lblEstadoValue == null) return;
            lblEstadoValue.Text = text;
            lblEstadoValue.ForeColor = busy ? statusBusyColor : statusIdleColor;
        }

        private void SetBusy(bool busy, string status)
        {
            btnInstallAll.Enabled = !busy;
            btnSelectAll.Enabled = !busy;
            btnDeselectAll.Enabled = !busy;
            btnDriversBackup.Enabled = !busy;
            btnDriversRestore.Enabled = !busy;
            SetEngineStatus(status, busy);
        }

        private Button CreateButton(string text, Point loc, Size size, EventHandler onClick)
        {
            Button btn = new Button
            {
                Text = text,
                Location = loc,
                Size = size,
                Font = new Font("Consolas", 9, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private void ApplyTheme(ColorTheme theme)
        {
            currentTheme = theme;
            this.BackColor = theme.Background;
            headerPanel.BackColor = theme.Background;

            asciiLabel.ForeColor = theme.Accent;
            taglineLabel.ForeColor = theme.Accent;
            titleLabel.ForeColor = theme.Accent;
            creditLabel.ForeColor = theme.Accent;
            subtitleLabel.ForeColor = Color.FromArgb(165, 165, 165);
            badgeLabel.ForeColor = theme.Accent;
            badgeLabel.Invalidate();

            StyleChip(chipEstado, lblEstadoCaption, lblEstadoValue, theme);
            StyleChip(chipSeleccionados, lblSelCaption, lblSelValue, theme);
            lblSelValue.ForeColor = theme.Accent;

            panelCatBar.BackColor = theme.Background;
            catListBox.BackColor = theme.Background;
            catListBox.ForeColor = theme.Foreground;
            foreach (var b in catButtons) StyleButton(b, theme);

            // Módulo drivers
            panelDrivers.BackColor = theme.Background;
            lblDriversInfo.BackColor = theme.Background;
            lblDriversInfo.ForeColor = Color.FromArgb(200, 200, 200);
            foreach (var b in driverButtons) StyleButton(b, theme);

            if (currentCategory != null) SelectCategory(currentCategory); // reaplica el resaltado activo

            logTextBox.BackColor = Color.FromArgb(5, 5, 5);
            logTextBox.ForeColor = theme.Foreground;

            StyleButton(btnSelectAll, theme);
            StyleButton(btnDeselectAll, theme);
            StyleButton(btnClearLog, theme);
            StyleButton(btnInstallAll, theme, true);

            foreach (Control ctrl in themePanel.Controls)
                if (ctrl is Button b) StyleButton(b, theme);

            SaveConfig();   // recuerda el color de énfasis para la próxima sesión
            AppendLog($"CAMBIO DE TEMA APLICADO: [{theme.Name}]");
        }

        private void StyleChip(Panel chip, Label caption, Label value, ColorTheme theme)
        {
            chip.BackColor = theme.ButtonBg;
            caption.BackColor = theme.ButtonBg;
            value.BackColor = theme.ButtonBg;
            caption.ForeColor = theme.Foreground;
            if (value == lblEstadoValue)
                value.ForeColor = statusIdleColor;
            chip.Invalidate();
        }

        private void StyleButton(Button btn, ColorTheme theme, bool isHighlight = false)
        {
            btn.BackColor = isHighlight ? theme.Accent : theme.ButtonBg;
            btn.ForeColor = isHighlight ? theme.Background : theme.Accent;
            btn.FlatAppearance.BorderColor = theme.Border;
            btn.FlatAppearance.BorderSize = 1;
        }

        // Marca solo los programas de la pestaña visible (en Drivers Backup no hay lista).
        private void CheckCurrentTab()
        {
            if (currentCategory == DRIVERS_BACKUP) return;
            SetVisibleChecks(true);
        }

        // Desmarca los programas de TODAS las pestañas.
        private void UncheckAll()
        {
            foreach (var it in softwareList) it.IsChecked = false;
            SetVisibleChecks(false);
        }

        private void SetVisibleChecks(bool state)
        {
            for (int i = 0; i < catListBox.Items.Count; i++)
                catListBox.SetItemChecked(i, state);   // ItemCheck actualiza IsChecked
            UpdateSelectedCount();
        }

        // ================= LOG =================
        private void AppendLog(string text, bool isError = false)
        {
            string timeStamp = DateTime.Now.ToString("HH:mm:ss");
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.SelectionLength = 0;

            logTextBox.SelectionColor = currentTheme.Border;
            logTextBox.AppendText($"[{timeStamp}] ");

            logTextBox.SelectionColor = isError ? Color.Red : currentTheme.Accent;
            logTextBox.AppendText(text + "\n");

            logTextBox.ScrollToCaret();
        }

        private void LogUI(string text, bool isError = false)
        {
            if (logTextBox.InvokeRequired) logTextBox.BeginInvoke((Action)(() => AppendLog(text, isError)));
            else AppendLog(text, isError);
        }

        // ================= INSTALACIÓN DE SOFTWARE =================
        private async Task StartInstallationProcess()
        {
            var seleccionados = softwareList.Where(i => i.IsChecked).ToList();
            if (seleccionados.Count == 0)
            {
                MessageBox.Show("No has seleccionado ningún programa de la lista.", "PCPI - Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetBusy(true, "COMPROBANDO WINGET...");
            string wingetProblem = await CheckWingetAsync();
            if (wingetProblem != null)
            {
                SetBusy(false, "EN ESPERA");
                AppendLog("==========================================================");
                AppendLog("NO SE PUEDE INSTALAR: " + wingetProblem, true);
                AppendLog("==========================================================");
                MessageBox.Show(
                    wingetProblem + Environment.NewLine + Environment.NewLine +
                    "Instala/actualiza 'Instalador de aplicaciones' (App Installer) desde la Microsoft Store " +
                    "y vuelve a intentarlo.",
                    "PCPI - Winget no disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true, "INSTALANDO...");
            AppendLog("==========================================================");
            AppendLog($"INICIANDO INSTALACIÓN DE {seleccionados.Count} PROGRAMAS...");
            AppendLog("==========================================================");

            int okCount = 0, failCount = 0, n = 0;
            var fallidos = new List<string>();
            const int maxIntentos = 3;
            foreach (var item in seleccionados)
            {
                n++;
                AppendLog($"[{n}/{seleccionados.Count}] {item.Name}");

                bool success = false;
                int lastCode = -1;
                for (int intento = 1; intento <= maxIntentos; intento++)
                {
                    if (intento > 1)
                    {
                        AppendLog($"      reintentando ({intento}/{maxIntentos})...");
                        await Task.Delay(2500);
                    }
                    lastCode = await RunWithProgressAsync(item, intento, maxIntentos);
                    success = lastCode == 0 || IsAlreadyInstalled(lastCode) || IsRebootPending(lastCode);
                    if (success || !IsRetryable(lastCode)) break;
                }

                if (success) okCount++;
                else { failCount++; fallidos.Add(item.Name); }
            }

            AppendLog("==========================================================");
            AppendLog($"PROCESO FINALIZADO. OK: {okCount}  ·  FALLOS: {failCount}", failCount > 0);
            if (fallidos.Count > 0)
            {
                AppendLog("Programas que no se pudieron instalar (tras reintentos):", true);
                foreach (var nombre in fallidos) AppendLog("   · " + nombre, true);
            }
            AppendLog("==========================================================");
            SetBusy(false, "EN ESPERA");
        }

        // Comprueba que winget existe y responde antes de lanzar ninguna instalación.
        // Sin esto, en PCs sin App Installer (Windows N/LTSC, cuentas restringidas, etc.)
        // cada programa seleccionado fallaba por separado con el mismo motivo real.
        private async Task<string> CheckWingetAsync()
        {
            Process p;
            var tcs = new TaskCompletionSource<int>();
            try
            {
                p = new Process
                {
                    EnableRaisingEvents = true,
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c winget --version",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                p.Exited += (s, e) => { try { tcs.TrySetResult(p.ExitCode); } catch { tcs.TrySetResult(-1); } };
                p.Start();
            }
            catch
            {
                return "No se pudo ejecutar 'winget' en este equipo (cmd.exe no disponible).";
            }

            var completed = await Task.WhenAny(tcs.Task, Task.Delay(8000));
            if (completed != tcs.Task)
            {
                try { p.Kill(); } catch { }
                return "'winget' no respondió a tiempo. Puede faltar el componente 'Instalador de aplicaciones' (App Installer).";
            }

            try { p.Dispose(); } catch { }
            int code = tcs.Task.Result;
            if (code != 0)
                return "'winget' no está disponible en este equipo (código " + code + "). Falta o es demasiado antiguo 'Instalador de aplicaciones' (App Installer).";

            return null;
        }

        // ---- Barra de progreso + porcentaje por aplicación (en color de acento) ----
        private int progressLineStart = -1;

        private static string BuildBar(int pct)
        {
            const int W = 24;
            if (pct < 0) pct = 0; if (pct > 100) pct = 100;
            int fill = pct * W / 100;
            return "[" + new string('#', fill) + new string('-', W - fill) + "] " + pct.ToString().PadLeft(3) + "%";
        }

        private void ProgressBegin()
        {
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.SelectionColor = currentTheme.Border;
            logTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}]   ");
            progressLineStart = logTextBox.TextLength;
        }

        private void ProgressUpdate(string text, Color color)
        {
            if (progressLineStart < 0) return;
            logTextBox.SelectionStart = progressLineStart;
            logTextBox.SelectionLength = logTextBox.TextLength - progressLineStart;
            logTextBox.SelectionColor = color;
            logTextBox.SelectedText = text;
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.ScrollToCaret();
        }

        private void ProgressEnd()
        {
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.SelectionColor = logTextBox.ForeColor;
            logTextBox.AppendText("\n");
            progressLineStart = -1;
        }

        private async Task<int> RunWithProgressAsync(SoftwareItem item, int intento = 1, int maxIntentos = 1)
        {
            ProgressBegin();
            int pct = 0;
            string etiqueta = item.Name + (maxIntentos > 1 ? $"  (intento {intento}/{maxIntentos})" : "");
            ProgressUpdate(BuildBar(pct) + "  " + etiqueta, currentTheme.Accent);

            // Guarda las últimas líneas útiles de winget para mostrarlas si falla.
            var tail = new Queue<string>();
            void Capture(string line)
            {
                if (string.IsNullOrWhiteSpace(line)) return;
                line = line.Trim();
                if (line.Length == 0 || line.All(ch => ch == '-' || ch == '\\' || ch == '/' || ch == '|' || ch == '.')) return;
                lock (tail)
                {
                    tail.Enqueue(line);
                    while (tail.Count > 8) tail.Dequeue();
                }
            }

            var tcs = new TaskCompletionSource<int>();
            Process p;
            try
            {
                p = new Process
                {
                    EnableRaisingEvents = true,
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c " + item.Command,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    }
                };
                p.Exited += (s, e) => { try { tcs.TrySetResult(p.ExitCode); } catch { tcs.TrySetResult(-1); } };
                p.OutputDataReceived += (s, e) => Capture(e.Data);
                p.ErrorDataReceived += (s, e) => Capture(e.Data);
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
            }
            catch (Exception ex)
            {
                ProgressUpdate(BuildBar(pct) + "  " + etiqueta + "  ·  ERROR: " + ex.Message, Color.Red);
                ProgressEnd();
                return -1;
            }

            // winget no da % fiable al redirigir su salida -> se estima y se completa al terminar
            while (!tcs.Task.IsCompleted)
            {
                await Task.WhenAny(tcs.Task, Task.Delay(160));
                if (tcs.Task.IsCompleted) break;
                pct += Math.Max(1, (93 - pct) / 10);
                if (pct > 93) pct = 93;
                ProgressUpdate(BuildBar(pct) + "  " + etiqueta, currentTheme.Accent);
            }

            int code = tcs.Task.Result;

            if (code == 0)
            {
                ProgressUpdate(BuildBar(100) + "  " + etiqueta + "  ·  OK", currentTheme.Accent);
                ProgressEnd();
            }
            else if (IsAlreadyInstalled(code))
            {
                ProgressUpdate(BuildBar(100) + "  " + etiqueta + "  ·  YA INSTALADO", currentTheme.Accent);
                ProgressEnd();
            }
            else if (IsRebootPending(code))
            {
                ProgressUpdate(BuildBar(100) + "  " + etiqueta + "  ·  OK (reinicia el equipo para terminar)", currentTheme.Accent);
                ProgressEnd();
            }
            else
            {
                string why = WingetExplain(code);
                ProgressUpdate(BuildBar(pct) + "  " + etiqueta + "  ·  ERROR (" + code + ")" + (why.Length > 0 ? " " + why : ""), Color.Red);
                ProgressEnd();
                // La salida puede llegar algo despues de que termine el proceso; se espera como mucho 1 s.
                try { await Task.WhenAny(p.WaitForExitAsync(), Task.Delay(1000)); } catch { }
                string[] snap;
                lock (tail) snap = tail.ToArray();
                foreach (var l in snap) LogUI("      " + l, true);
            }

            try { p.Dispose(); } catch { }
            return code;
        }

        // El significado de cada código se puede consultar con: winget error 0x8A15XXXX
        // Códigos transitorios (red/descarga/bloqueo temporal) donde reintentar tiene sentido.
        // No se reintenta si requiere admin, si no hay instalador aplicable, o si se canceló a mano.
        private static bool IsRetryable(int code)
        {
            switch (code)
            {
                case unchecked((int)0x8A150008): // descarga fallida
                case unchecked((int)0x8A150011): // hash del instalador no coincide (manifiesto desfasado)
                case unchecked((int)0x8A150102): // hay otra instalacion en curso
                case unchecked((int)0x8A150107): // sin conexion a internet
                case 1603:                       // fallo del instalador MSI (a veces transitorio)
                case 1618:                       // otra instalacion MSI en curso
                case -1:                         // no se pudo lanzar el proceso
                    return true;
                default:
                    return false;
            }
        }

        // winget: "ya instalado" / "no hay actualizacion aplicable" -> para PCPI es un OK.
        private static bool IsAlreadyInstalled(int code) =>
            code == unchecked((int)0x8A150061) ||   // PACKAGE_ALREADY_INSTALLED
            code == unchecked((int)0x8A15010D) ||   // INSTALL_ALREADY_INSTALLED (otra version)
            code == unchecked((int)0x8A15002B) ||   // UPDATE_NOT_APPLICABLE
            code == unchecked((int)0x8A15004F);     // UPGRADE_VERSION_NOT_NEWER

        // Instalado correctamente, pero hay que reiniciar para terminar -> tambien es un OK.
        private static bool IsRebootPending(int code) =>
            code == unchecked((int)0x8A150109) ||   // INSTALL_REBOOT_REQUIRED_TO_FINISH
            code == unchecked((int)0x8A15010B);     // INSTALL_REBOOT_INITIATED

        private static string WingetExplain(int code)
        {
            switch (code)
            {
                case unchecked((int)0x8A150011): return "· hash del instalador no coincide con el manifiesto de winget (paquete 'evergreen' desfasado; reintenta en unos dias o instalalo a mano)";
                case unchecked((int)0x8A150008): return "· descarga fallida (sin conexion?)";
                case unchecked((int)0x8A15000A): return "· indice de winget corrupto (prueba 'winget source reset --force' como administrador)";
                case unchecked((int)0x8A150010): return "· no hay instalador aplicable para este equipo";
                case unchecked((int)0x8A150014): return "· paquete no encontrado en winget (ID retirado o cambiado)";
                case unchecked((int)0x8A150019): return "· requiere ejecutar PCPI como administrador";
                case unchecked((int)0x8A150101): return "· el programa esta abierto; cierralo y reintenta";
                case unchecked((int)0x8A150102): return "· hay otra instalacion en curso";
                case unchecked((int)0x8A150103): return "· archivos en uso; cierra el programa y reintenta";
                case unchecked((int)0x8A150105): return "· no hay espacio en el disco";
                case unchecked((int)0x8A150107): return "· sin conexion a internet";
                case unchecked((int)0x8A15010A): return "· reinicia el equipo y vuelve a intentarlo";
                case unchecked((int)0x8A15010C): return "· cancelado";
                case 1603: return "· fallo del instalador MSI (1603)";
                case 1618: return "· otra instalacion MSI en curso (1618)";
                case -1: return "· no se pudo lanzar winget (¿instalado?)";
                default: return "";
            }
        }

        // ================= MÓDULO COPIAR / RESTAURAR DRIVERS =================
        private Task<int> RunNativeAsync(string command)
        {
            var tcs = new TaskCompletionSource<int>();
            Process p;
            try
            {
                p = new Process
                {
                    EnableRaisingEvents = true,
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c " + command,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    }
                };
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
                return tcs.Task;
            }

            p.OutputDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) LogUI("   " + e.Data.TrimEnd()); };
            p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) LogUI("   " + e.Data.TrimEnd(), true); };
            p.Exited += (s, e) =>
            {
                int c;
                try { c = p.ExitCode; } catch { c = -1; }
                try { p.Dispose(); } catch { }
                tcs.TrySetResult(c);
            };

            try
            {
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
            return tcs.Task;
        }

        private async Task BackupDriversAsync()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string dest = Path.Combine(desktop, "PCPI_Drivers_Backup");

            SetBusy(true, "COPIANDO DRIVERS...");
            AppendLog("==========================================================");
            AppendLog("COPIA / EXPORTACION DE CONTROLADORES (DISM)");
            try
            {
                Directory.CreateDirectory(dest);
                AppendLog("Carpeta destino: " + dest);
                AppendLog("Exportando... puede tardar varios minutos, no cierres la ventana.");

                string cmd = "dism /online /export-driver /destination:\"" + dest + "\"";
                int code = await RunNativeAsync(cmd);

                if (code == 0 || code == 3010)
                {
                    AppendLog("COPIA DE DRIVERS COMPLETADA CORRECTAMENTE.");
                    AppendLog(">> Copia la carpeta 'PCPI_Drivers_Backup' a un pendrive USB ANTES de formatear <<");
                    try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dest + "\"") { UseShellExecute = true }); } catch { }
                }
                else
                {
                    AppendLog("DISM termino con codigo " + code + ". Si es un error de permisos, ejecuta PCPI como administrador.", true);
                }
            }
            catch (Exception ex)
            {
                AppendLog("ERROR en la copia de drivers: " + ex.Message, true);
            }
            finally
            {
                AppendLog("==========================================================");
                SetBusy(false, "EN ESPERA");
            }
        }

        private async Task RestoreDriversAsync()
        {
            string src;
            using (var fbd = new FolderBrowserDialog
            {
                Description = "Selecciona la carpeta de backup de drivers (Escritorio o pendrive USB)",
                ShowNewFolderButton = false
            })
            {
                string def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PCPI_Drivers_Backup");
                if (Directory.Exists(def)) fbd.SelectedPath = def;
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                src = fbd.SelectedPath;
            }

            SetBusy(true, "RESTAURANDO DRIVERS...");
            AppendLog("==========================================================");
            AppendLog("RESTAURACION DE CONTROLADORES (PNPUTIL)");
            AppendLog("Origen: " + src);
            try
            {
                string cmd = "pnputil /add-driver \"" + src + "\\*.inf\" /subdirs /install";
                int code = await RunNativeAsync(cmd);

                if (code == 0 || code == 3010 || code == 259)
                    AppendLog("RESTAURACION DE DRIVERS FINALIZADA. Reinicia el equipo para aplicar todos los cambios.");
                else
                    AppendLog("PNPUTIL termino con codigo " + code + ". Si es un error de permisos, ejecuta PCPI como administrador.", true);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR en la restauracion de drivers: " + ex.Message, true);
            }
            finally
            {
                AppendLog("==========================================================");
                SetBusy(false, "EN ESPERA");
            }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
