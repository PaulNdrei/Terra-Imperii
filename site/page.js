// The language, the moving background and the copy buttons. Without this file, the page still works in English.
const texts = {
  es: window.spanish,
  en: {
    soon: "Coming soon",
    play: "Move the background",
    copied: "Copied. Now paste it.",
    "not-copied": "The browser did not copy it. The line is selected: press Ctrl+C.",
  },
};
const root = document.documentElement;
const about = document.querySelector('meta[name="description"]');
const parts = [
  ["data-t", (part) => part.innerHTML, (part, text) => (part.innerHTML = text)],
  ["data-alt", (part) => part.alt, (part, text) => (part.alt = text)],
  [
    "data-label",
    (part) => part.getAttribute("aria-label"),
    (part, text) => part.setAttribute("aria-label", text),
  ],
];

// The page itself holds the English texts.
for (const [name, read] of parts) {
  for (const part of document.querySelectorAll(`[${name}]`)) texts.en[part.getAttribute(name)] = read(part);
}
texts.en["page.title"] = document.title;
texts.en["page.about"] = about.content;
const say = (key) => texts[root.lang][key];

const living = document.getElementById("living");
const still = document.getElementById("still");
const said = document.getElementById("said");
const nameStill = () => (still.textContent = say(living.paused ? "play" : "pause"));

// This is not a cookie: it stays in the browser. Some browsers block it, and then the choice lasts for one visit.
function remembered(language) {
  try {
    if (language) localStorage.setItem("language", language);
    return localStorage.getItem("language");
  } catch {
    return null;
  }
}

function speak(language) {
  root.lang = language;
  for (const [name, , write] of parts) {
    for (const part of document.querySelectorAll(`[${name}]`)) write(part, say(part.getAttribute(name)));
  }
  for (const picture of document.querySelectorAll("[data-picture]")) {
    picture.src = `media/${picture.dataset.picture}-${language}.webp`;
  }
  for (const button of document.querySelectorAll("[data-language]")) {
    button.setAttribute("aria-pressed", String(button.dataset.language === language));
  }
  for (const heading of document.querySelectorAll("[data-soon] h3")) {
    const mark = document.createElement("span");
    mark.className = "soon";
    mark.textContent = say("soon");
    heading.append(" ", mark);
  }
  document.title = say("page.title");
  about.content = say("page.about");
  said.textContent = "";
  nameStill();
}

for (const button of document.querySelectorAll("[data-language]")) {
  button.addEventListener("click", () => {
    remembered(button.dataset.language);
    speak(button.dataset.language);
  });
}
const wanted = [remembered(), ...navigator.languages.map((name) => name.slice(0, 2))];
speak(wanted.find((name) => name in texts) ?? "en");

// The background moves after the page is ready. It stays still for a person who wants less motion or less data.
function move() {
  if (!living.src) living.src = "media/hero.mp4";
  living.play().catch(nameStill);
}
const calm = matchMedia("(prefers-reduced-motion: reduce)");
still.hidden = false;
still.addEventListener("click", () => (living.paused ? move() : living.pause()));
living.addEventListener("play", nameStill);
living.addEventListener("pause", nameStill);
calm.addEventListener("change", () => calm.matches && living.pause());
addEventListener("load", () => !calm.matches && !navigator.connection?.saveData && move());

// Two moving pictures at the same time are too many.
document.getElementById("film").addEventListener("play", () => living.pause());

// The system of the visitor comes first.
if (/Linux/.test(navigator.userAgent) && !/Android/.test(navigator.userAgent)) {
  document.querySelector(".ways").prepend(document.getElementById("linux"));
}

for (const button of document.querySelectorAll("[data-copy]")) {
  button.addEventListener("click", async () => {
    const line = document.getElementById(button.dataset.copy);
    // The answer appears beside the button, also on a small screen.
    button.after(said);
    try {
      await navigator.clipboard.writeText(line.textContent.trim());
      said.textContent = say("copied");
    } catch {
      getSelection().selectAllChildren(line);
      said.textContent = say("not-copied");
    }
  });
}
