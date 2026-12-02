import { readFileSync } from "node:fs";
import { join } from "node:path";
import { afterEach, describe, expect, it, vi } from "vitest";

// The tests run from ui/, where the page's file is. Under jsdom, import.meta.url is no file URL.
const html = readFileSync(join(process.cwd(), "index.html"), "utf8");

/** The classes `<html>` starts with, as the file writes them. */
const startClasses = /<html[^>]*\sclass="([^"]*)"/.exec(html)?.[1];

/** The one script that runs before the page's module: the theme's. */
const themeScript = /<script>([\s\S]*?)<\/script>/.exec(html)?.[1];

/** Loads `index.html` as far as its theme script, with the system's color scheme set. */
function startWith(scheme: "dark" | "light"): void {
  document.documentElement.className = startClasses ?? "";
  vi.stubGlobal("matchMedia", (query: string) => ({
    matches: query === `(prefers-color-scheme: ${scheme})`,
  }));
  // oxlint-disable-next-line no-new-func -- runs the page's own inline script, read from disk
  new Function(themeScript ?? "")();
}

describe("index.html", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    document.documentElement.className = "";
  });

  it("starts dark, and has a script that runs before the page", () => {
    expect(startClasses).toBe("dark");
    expect(themeScript).toBeDefined();
  });

  it("starts light when the color scheme the host set is light", () => {
    startWith("light");

    expect(document.documentElement).not.toHaveClass("dark");
  });

  it("stays dark when the color scheme is dark", () => {
    startWith("dark");

    expect(document.documentElement).toHaveClass("dark");
  });
});
