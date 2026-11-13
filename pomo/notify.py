def notify(title: str, message: str, sound: bool = True) -> None:
    try:
        from plyer import notification
        notification.notify(
            title=title, message=message, timeout=10, app_name="pomo"
        )
    except Exception:
        pass  # bildirim başarısız olsa da sessizce devam et
    if sound:
        print("\a", end="", flush=True)  # terminal zili