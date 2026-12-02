import type { Bridge } from "@/protocol/bridge";

/**
 * Switches between the dark and light themes. `<html>` carries the `dark` class in the dark
 * theme. The host colors the window's title bar to match and remembers the theme; at the next
 * launch the script in `index.html` starts the page in it.
 */
export function toggleTheme(bridge: Bridge): void {
  const dark = document.documentElement.classList.toggle("dark");
  bridge.send({ command: "setTheme", theme: dark ? "dark" : "light" });
}
