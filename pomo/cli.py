import typer
from rich.console import Console
from rich.table import Table
from rich.panel import Panel

from .config import load_config, CONFIG_FILE
from .timer import run_timer
from .notify import notify
from .db import init_db, save_session, get_stats

app = typer.Typer(help="🍅 Terminal Pomodoro Zamanlayıcı", no_args_is_help=True)
console = Console()


@app.command()
def start(
    work: int = typer.Option(None, "--work", "-w", help="Çalışma süresi (dk)"),
    break_: int = typer.Option(None, "--break", "-b", help="Mola süresi (dk)"),
    cycles: int = typer.Option(1, "--cycles", "-c", help="Kaç pomodoro?"),
):
    """Bir pomodoro döngüsü başlat."""
    cfg = load_config()
    work = work or cfg["work_minutes"]
    break_ = break_ or cfg["short_break_minutes"]
    init_db()

    for i in range(1, cycles + 1):
        console.rule(f"[bold green]Pomodoro {i}/{cycles}")

        completed = run_timer(work, "🍅 Çalışma", "green")
        save_session(work, "work", completed)

        if not completed:
            console.print("[dim]Yarıda kesildi, kaydedildi.[/dim]")
            raise typer.Exit(0)

        notify("Pomodoro tamamlandı! 🍅", f"{work} dakika çalışma bitti. Mola zamanı!")

        if i < cycles:
            console.print()
            run_timer(break_, "☕ Mola", "cyan")
            save_session(break_, "break", True)
            notify("Mola bitti!", "Yeni pomodoro'ya hazır mısın?")

    console.print(Panel("[bold green]✨ Tüm pomodoro'lar tamamlandı![/bold green]", expand=False))


@app.command()
def stats():
    """İstatistiklerini göster."""
    init_db()
    s = get_stats()
    table = Table(title="📊 Pomodoro İstatistiklerin", show_header=False)
    table.add_column("Metrik", style="cyan")
    table.add_column("Değer", style="bold")
    table.add_row("Bugün (seans)", str(s["today_sessions"]))
    table.add_row("Bugün (dakika)", str(s["today_minutes"]))
    table.add_row("Toplam (seans)", str(s["total_sessions"]))
    h, m = divmod(s["total_minutes"], 60)
    table.add_row("Toplam (süre)", f"{h}s {m}dk")
    console.print(table)


@app.command()
def config():
    """Aktif yapılandırmayı göster."""
    cfg = load_config()
    console.print(Panel.fit(str(cfg), title=f"Ayarlar ({CONFIG_FILE})"))


if __name__ == "__main__":
    app()