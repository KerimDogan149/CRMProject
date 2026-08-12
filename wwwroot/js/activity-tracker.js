// Heartbeat Logic for Time Tracking
(function() {
    let _userTimeLastActivity = Date.now();
    
    const updateActivity = () => _userTimeLastActivity = Date.now();
    document.addEventListener('mousemove', updateActivity);
    document.addEventListener('keydown', updateActivity);
    document.addEventListener('scroll', updateActivity);
    document.addEventListener('click', updateActivity);

    // Sayfa yüklendiğinde hemen bir sinyal gönder
    fetch('/UserTime/Heartbeat', { method: 'POST' }).catch(e => console.error(e));

    setInterval(() => {
        // If there has been activity within the last 5 minutes (300000 ms), send ping
        if (Date.now() - _userTimeLastActivity < 300000) {
            fetch('/UserTime/Heartbeat', { method: 'POST' })
                .catch(err => console.error("Heartbeat sync error:", err));
        }
    }, 60000); // Send ping every 60 seconds
})();
