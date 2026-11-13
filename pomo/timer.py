import time
from rich.console import Console
from rich.progress import (
    BarColumn, Progress, SpinnerColumn,
    TextColumn, TimeRemainingColumn,
)
from rich.panel import Panel
from rich.align import Align

console = Console()


def run_timer(minutes: int, label: str, color: str = "green") -> bool:
    """Belirtilen süre kadar sayaç çalıştırır. Tamamlanırsa True, Ctrl+C ile kesilirse False."""
    total_seconds = minutes * 60
    console.print(
        Panel(
            Align.center(f"[bold {color}]{label}[/bold {color}]\n{minutes} dakika"),
            expand=False,
        )
    )

    start = time.time()
    try:
        with Progress(
            SpinnerColumn(),
            TextColumn("[progress.description]{task.description}"),
            BarColumn(),
            TextColumn("{task.percentage:>3.0f}%"),
            TimeRemainingColumn(),
            console=console,
        ) as progress:
            task = progress.add_task(f"[{color}]{label}[/{color}]", total=total_seconds)
            while not progress.finished:
                elapsed = time.time() - start
                progress.update(task, completed=min(elapsed, total_seconds))
                time.sleep(0.3)
        return True
    except KeyboardInterrupt:
        console.print("\n[yellow]⏸  Durduruldu[/yellow]")
        return False