(() => {
    const root = document.querySelector('[data-parallax-root]');
    if (root) {
        root.addEventListener('pointermove', (event) => {
            const { clientX, clientY } = event;
            const x = (clientX / window.innerWidth - 0.5) * 14;
            const y = (clientY / window.innerHeight - 0.5) * 14;

            document.querySelectorAll('[data-depth]').forEach((element) => {
                const depth = Number(element.getAttribute('data-depth') || 0.1);
                element.style.transform = `translate3d(${x * depth}px, ${y * depth}px, 0)`;
            });
        });
    }

    const cameraBtn = document.getElementById('cameraAnalyzeBtn');
    const moodSelect = document.getElementById('moodSelect');
    const cameraEnabledField = document.getElementById('cameraEnabled');

    if (!cameraBtn || !moodSelect || !cameraEnabledField) {
        return;
    }

    cameraBtn.addEventListener('click', async () => {
        cameraBtn.disabled = true;
        cameraBtn.textContent = 'Analyzing...';

        const isAllowed = window.confirm('Allow optional camera vibe check? Just for fun, no image storage.');
        if (!isAllowed) {
            cameraBtn.disabled = false;
            cameraBtn.textContent = 'Use Camera Vibe';
            return;
        }

        try {
            const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
            const track = stream.getVideoTracks()[0];

            const imageCapture = new ImageCapture(track);
            const bitmap = await imageCapture.grabFrame();
            const canvas = document.createElement('canvas');
            canvas.width = bitmap.width;
            canvas.height = bitmap.height;
            const ctx = canvas.getContext('2d');
            ctx.drawImage(bitmap, 0, 0);

            const base64Image = canvas.toDataURL('image/jpeg', 0.8);
            track.stop();

            const response = await fetch('/api/mood/analyze', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ base64Image })
            });

            if (!response.ok) {
                throw new Error('Mood analyze failed');
            }

            const payload = await response.json();
            moodSelect.value = payload.mood ?? 'focus';
            cameraEnabledField.value = 'true';
            cameraBtn.textContent = 'Camera Vibe Ready';
        } catch {
            const moods = ['calm', 'hype', 'focus', 'chaos'];
            moodSelect.value = moods[Math.floor(Math.random() * moods.length)];
            cameraEnabledField.value = 'true';
            cameraBtn.textContent = 'Fallback Mood Applied';
        } finally {
            setTimeout(() => {
                cameraBtn.disabled = false;
            }, 400);
        }
    });
})();
