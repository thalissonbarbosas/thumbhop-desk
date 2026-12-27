using System.Collections.Generic;
using System.Globalization;

static class Strings
{
    public static readonly string[] Languages = { "en", "pt", "es" }, LanguageNames = { "English", "Português (Brasil)", "Español" };

    static readonly Dictionary<string, string[]> all = new Dictionary<string, string[]>
    {
        { "controller", new[] { "Xbox controller", "Controle Xbox", "Mando Xbox" } },
        { "no_controller", new[] { "No controller", "Nenhum controle", "Ningún mando" } },
        { "connected", new[] { "Controller connected", "Controle conectado", "Mando conectado" } },
        { "tab_control", new[] { "Controller", "Controle", "Mando" } },
        { "tab_mouse", new[] { "Mouse", "Mouse", "Ratón" } },
        { "tab_apps", new[] { "Apps", "Apps", "Apps" } },
        { "tab_shortcuts", new[] { "Shortcuts", "Atalhos", "Atajos" } },
        { "tab_settings", new[] { "Settings", "Ajustes", "Ajustes" } },
        { "control_hint", new[] { "Hold View and press another button", "Segure View e aperte outro botão", "Mantén pulsado View y pulsa otro botón" } },
        { "mouse_hint", new[] { "Turns on by itself in open apps, notifications and the keyboard", "Liga sozinho em apps abertos, notificações e teclado", "Se activa solo en apps abiertas, notificaciones y teclado" } },
        { "apps_hint", new[] { "The two apps at the top of the quick menu", "Os dois apps no topo do menu rápido", "Las dos apps de arriba en el menú rápido" } },
        { "shortcuts_hint", new[] { "View plus the button on the right", "View mais o botão à direita", "View más el botón de la derecha" } },
        { "settings_hint", new[] { "Theme, language and startup", "Tema, idioma e inicialização", "Tema, idioma e inicio" } },
        { "main_button", new[] { "Quick menu", "Menu rápido", "Menú rápido" } },
        { "main_detail", new[] { "Hold it alone for the menu, or press another button with it", "Segure sozinho para abrir o menu, ou aperte outro botão junto", "Mantenlo solo para abrir el menú, o pulsa otro botón a la vez" } },
        { "rename_detail", new[] { "Rename this controller", "Mudar o nome deste controle", "Cambiar el nombre de este mando" } },
        { "pause", new[] { "Pause the game in the menu", "Pausar o jogo no menu", "Pausar el juego en el menú" } },
        { "pause_detail", new[] { "For games in exclusive full screen. Turn off if you play online", "Para jogos em tela cheia exclusiva. Desligue se jogar online", "Para juegos en pantalla completa exclusiva. Desactívalo si juegas en línea" } },
        { "nvidia", new[] { "NVIDIA overlay shortcuts", "Atalhos do overlay da NVIDIA", "Atajos del overlay de NVIDIA" } },
        { "nvidia_detail", new[] { "R3 and D-pad: up for statistics, right for detail, down for the panel", "R3 e direcional: cima estatísticas, direita detalhes, baixo painel", "R3 y cruceta: arriba estadísticas, derecha detalle, abajo panel" } },
        { "on", new[] { "On", "Ligado", "Activado" } },
        { "off", new[] { "Off", "Desligado", "Desactivado" } },
        { "app_one", new[] { "App 1", "App 1", "App 1" } },
        { "app_two", new[] { "App 2", "App 2", "App 2" } },
        { "choose_app", new[] { "Choose an app", "Escolha um app", "Elige una app" } },
        { "none", new[] { "None", "Nenhum", "Ninguno" } },
        { "recents", new[] { "Open apps", "Apps abertos", "Apps abiertas" } },
        { "notifications", new[] { "Notifications", "Notificações", "Notificaciones" } },
        { "quick_settings", new[] { "Quick settings", "Ajustes rápidos", "Ajustes rápidos" } },
        { "keyboard", new[] { "Keyboard", "Teclado", "Teclado" } },
        { "mouse", new[] { "Mouse mode", "Modo mouse", "Modo ratón" } },
        { "mouse_off", new[] { "Turn mouse off", "Desligar mouse", "Apagar ratón" } },
        { "mouse_is_on", new[] { "Mouse mode on", "Modo mouse ligado", "Modo ratón activado" } },
        { "mouse_waits", new[] { "The controller already works here. The cursor comes when you leave", "O controle já funciona aqui. O cursor aparece quando você sair", "El mando ya funciona aquí. El cursor aparece al salir" } },
        { "mouse_is_off", new[] { "Mouse mode off", "Modo mouse desligado", "Modo ratón desactivado" } },
        { "settings", new[] { "Settings", "Configurações", "Configuración" } },
        { "hold_one_second", new[] { "Hold for 1 second", "Segure por 1 segundo", "Mantén 1 segundo" } },
        { "press_button", new[] { "Press a button on the controller, or use the D-pad to cancel", "Aperte um botão no controle, ou use o direcional para cancelar", "Pulsa un botón del mando, o usa la cruceta para cancelar" } },
        { "keep_holding", new[] { "Keep holding B to close {0}", "Continue segurando B para fechar {0}", "Sigue pulsando B para cerrar {0}" } },
        { "nothing_to_close", new[] { "No app to close", "Nenhum aplicativo para fechar", "Ninguna app para cerrar" } },
        { "not_installed", new[] { "App not found", "App não encontrado", "App no encontrada" } },
        { "cursor_speed", new[] { "Cursor speed", "Velocidade do cursor", "Velocidad del cursor" } },
        { "scroll_speed", new[] { "Scroll speed", "Velocidade da rolagem", "Velocidad de desplazamiento" } },
        { "cmd_move", new[] { "Move the cursor", "Mover o cursor", "Mover el cursor" } },
        { "cmd_scroll", new[] { "Scroll", "Rolar", "Desplazar" } },
        { "cmd_precise", new[] { "Slower or faster cursor", "Cursor mais lento ou mais rápido", "Cursor más lento o más rápido" } },
        { "cmd_click", new[] { "Click, or hold to drag", "Clicar, ou segurar para arrastar", "Clic, o mantener para arrastrar" } },
        { "cmd_right", new[] { "Right click", "Clique direito", "Clic derecho" } },
        { "cmd_back", new[] { "Back", "Voltar", "Volver" } },
        { "cmd_close", new[] { "Close the app in front", "Fechar o app da frente", "Cerrar la app de delante" } },
        { "cmd_close_detail", new[] { "Hold for 2 seconds", "Segure por 2 segundos", "Mantén 2 segundos" } },
        { "cmd_volume", new[] { "Volume", "Volume", "Volumen" } },
        { "cmd_arrows", new[] { "Arrow keys", "Setas do teclado", "Teclas de flecha" } },
        { "cmd_tabs", new[] { "Previous or next tab", "Aba anterior ou próxima", "Pestaña anterior o siguiente" } },
        { "cmd_switch", new[] { "Switch to the last app", "Voltar ao último app", "Volver a la última app" } },
        { "cmd_enter", new[] { "Enter", "Enter", "Intro" } },
        { "cmd_escape", new[] { "Esc", "Esc", "Esc" } },
        { "theme", new[] { "Theme", "Tema", "Tema" } },
        { "theme_Night", new[] { "Night", "Noite", "Noche" } },
        { "theme_OneDark", new[] { "One Dark", "One Dark", "One Dark" } },
        { "theme_Nord", new[] { "Nord", "Nord", "Nord" } },
        { "theme_Light", new[] { "Light", "Claro", "Claro" } },
        { "theme_Sand", new[] { "Sand", "Areia", "Arena" } },
        { "language", new[] { "Language", "Idioma", "Idioma" } },
        { "startup", new[] { "Start with Windows", "Iniciar com o Windows", "Iniciar con Windows" } },
        { "startup_detail", new[] { "Only for your user", "Só para o seu usuário", "Solo para tu usuario" } },
        { "reset", new[] { "Restore defaults", "Restaurar padrões", "Restaurar valores" } },
        { "reset_detail", new[] { "Keeps your apps and controller names", "Mantém seus apps e os nomes dos controles", "Conserva tus apps y los nombres de los mandos" } },
        { "reset_again", new[] { "Press A again to confirm", "Aperte A de novo para confirmar", "Pulsa A otra vez para confirmar" } },
        { "quit", new[] { "Quit", "Sair", "Salir" } },
        { "save", new[] { "Save", "Salvar", "Guardar" } },
        { "hint_direct", new[] { "View + button: direct shortcut", "View + botão: atalho direto", "View + botón: atajo directo" } },
        { "hint_tabs", new[] { "Switch tab", "Trocar aba", "Cambiar pestaña" } },
        { "hint_change", new[] { "Change", "Alterar", "Cambiar" } },
        { "hint_clear", new[] { "Clear", "Remover", "Quitar" } },
        { "hint_adjust", new[] { "Adjust", "Ajustar", "Ajustar" } },
        { "hint_back", new[] { "Back", "Voltar", "Volver" } },
        { "hint_open", new[] { "Open", "Abrir", "Abrir" } },
        { "hint_close", new[] { "Close", "Fechar", "Cerrar" } },
        { "left_stick", new[] { "Left stick", "Analógico esquerdo", "Stick izquierdo" } },
        { "right_stick", new[] { "Right stick", "Analógico direito", "Stick derecho" } },
        { "dpad", new[] { "D-pad", "Direcional", "Cruceta" } },
    };

    public static int Index
    {
        get
        {
            string code = Engine.Config.Language == "" ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : Engine.Config.Language;
            return System.Math.Max(0, System.Array.IndexOf(Languages, code));
        }
    }

    public static string Get(string key) { return all[key][Index]; }
}