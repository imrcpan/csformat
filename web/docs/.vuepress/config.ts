import { viteBundler } from "@vuepress/bundler-vite";
import { defaultTheme } from "@vuepress/theme-default";
import { defineUserConfig } from "vuepress";

export default defineUserConfig({
  title: "csformat",
  description: "A configurable C# code formatter",
  bundler: viteBundler(),
  theme: defaultTheme({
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
