const releaseText = document.querySelector("#releaseText");

const messages = {
  "#downloadButton": "Opening the Windows installer on GitHub Releases...",
  "#downloadAndroidButton": "Downloading Android APK from GitHub Releases...",
  "#downloadMacButton": "Downloading macOS app bundle from GitHub Releases..."
};

Object.entries(messages).forEach(([selector, message]) => {
  const button = document.querySelector(selector);
  if (button && releaseText) {
    button.addEventListener("click", () => {
      releaseText.textContent = message;
    });
  }
});
