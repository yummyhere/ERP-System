const releaseButton = document.querySelector("#downloadButton");

releaseButton.addEventListener("click", () => {
  const releaseText = document.querySelector("#releaseText");
  releaseText.textContent = "Opening the Windows installer on GitHub Releases...";
});
