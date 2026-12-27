import { viteBundler } from "@vuepress/bundler-vite";
import { defaultTheme } from "@vuepress/theme-default";
import { fileURLToPath } from "node:url";
import { defineUserConfig } from "vuepress";

const logo = "/logo.svg";

export default defineUserConfig({
  title: "csformat",
  description: "A configurable C# code formatter",
  base: "/csformat/",
  public: fileURLToPath(new URL("../../../logo/", import.meta.url)),
  head: [
    [
      "link",
      { rel: "icon", type: "image/svg+xml", href: "/csformat/logo.svg" },
    ],
    [
      "script",
      {
        defer: true,
        src: "https://stats.xdm.one/script.js",
        "data-website-id": "cc3b6686-dd71-48b6-8490-d361ad3e22df",
      },
    ],
    [
      "script",
      {
        defer: true,
        src: "https://stats.xdm.one/recorder.js",
        "data-website-id": "cc3b6686-dd71-48b6-8490-d361ad3e22df",
      },
    ],
  ],
  bundler: viteBundler(),
  theme: defaultTheme({
    logo,
    navbar: [
      { text: "Docs", link: "/guide/" },
      { text: "GitHub", link: "https://github.com/imrcpan/csformat" },
    ],
    sidebar: [
      {
        text: "Guide",
        items: ["/guide/", "/guide/install", "/guide/usage"],
      },
      {
        text: "Configure",
        items: [
          "/configure/",
          {
            text: "Format",
            items: [
              "/configure/layout",
              "/configure/spacing",
              "/configure/braces",
              "/configure/wrapping",
            ],
          },
          { text: "EditorConfig", items: ["/configure/editorconfig"] },
        ],
      },
    ],
  }),
});
