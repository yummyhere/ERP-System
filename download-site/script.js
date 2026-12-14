const releaseText = document.querySelector("#releaseText");

const messages = {
  "#downloadButton": "Downloading Windows installer (BeamTextileERP-Setup.exe)...",
  "#downloadAndroidButton": "Downloading Android APK (BeamTextileERP-Android.apk)...",
  "#downloadMacButton": "Downloading macOS app (BeamTextileERP-macOS.zip)..."
};

Object.entries(messages).forEach(([selector, message]) => {
  const button = document.querySelector(selector);
  if (button && releaseText) {
    button.addEventListener("click", () => {
      releaseText.textContent = message;
    });
  }
});

document.querySelectorAll("[data-download-msg]").forEach((el) => {
  el.addEventListener("click", () => {
    if (releaseText) {
      releaseText.textContent = el.getAttribute("data-download-msg");
    }
  });
});
