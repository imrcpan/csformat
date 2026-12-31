<script setup lang="ts">
import Layout from "@vuepress/theme-default/layouts/Layout.vue";

const files = [
  "src/CsFormat.Core/Format/OperatorSpacingStyle.cs",
  "src/CsFormat.Core/Format/BraceOptions.cs",
  "src/CsFormat.Core/Format/WrappingOptions.cs",
  "src/CsFormat.Core/Config/Parse/EditorConfigParser.cs",
  "src/CsFormat.Core/Config/Parse/FormatConfigParser.cs",
  "src/CsFormat.Core.Tests/FormatterInvariantTests.cs",
  "src/CsFormat.Core.Tests/CliStdinTests.cs",
  "src/CsFormat.Core/Format/CSharpFormatter.cs",
  "src/CsFormat.Core/Config/Parse/FormatConfigFileParser.cs",
  "src/CsFormat.Cli/UnifiedDiff.cs",
  "src/CsFormat.Core.Tests/UnitTest1.cs",
  "src/CsFormat.Cli/Program.cs",
];
</script>

<template>
  <Layout>
    <template #home-hero-image>
      <section class="terminal" aria-label="Example csformat output">
        <div class="titlebar" aria-hidden="true"></div>
        <div class="output" tabindex="0">
          <div>$ csformat</div>
          <div>csformat version 1.6.0</div>
          <div v-for="file in files" :key="file">
            <span>Pass</span> {{ file }}
          </div>
          <div class="summary">Style format complete!</div>
          <div>Pass {{ files.length }} files.</div>
          <div>Formatted 0 files.</div>
        </div>
      </section>
    </template>
  </Layout>
</template>

<style>
.vp-hero.has-image .container:has(.terminal) {
  align-items: center;
  gap: 2rem;
}

.vp-hero.has-image .main:has(+ .image .terminal) {
  width: auto;
  flex: 1;
  transform: translateY(-1rem);
}

@media (max-width: 59.999rem) {
  .vp-hero.has-image .main:has(+ .image .terminal) {
    transform: translateY(-2.5rem);
  }
}

.vp-hero .image:has(.terminal) {
  order: 3;
  width: min(100%, 38rem);
  margin: 0;
}

.vp-hero .image .image-container:has(.terminal) {
  width: 100%;
  height: auto;
  transform: none;
}

@media (min-width: 60rem) {
  .vp-hero .image:has(.terminal) {
    flex: 0 0 54%;
  }
}

@media (max-width: 39.999rem) {
  .vp-hero.has-image .actions {
    margin-bottom: 0.25rem;
  }

  .vp-hero .image:has(.terminal) {
    margin-top: -1.5rem;
  }
}

.terminal {
  position: relative;
  width: 100%;
  overflow: hidden;
  border: 1px solid #ffffff24;
  border-radius: 14px;
  background: #17141e;
  color: white;
  box-shadow: 0 18px 48px #29123430;
  text-align: left;
}

.terminal .titlebar {
  padding: 13px 16px;
  background: #282430;
}

.terminal .titlebar::before {
  content: "";
  display: block;
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background: #ff605c;
  box-shadow:
    18px 0 #ffbd44,
    36px 0 #00ca4e;
}

.terminal .output {
  padding: 1.25rem;
  overflow-x: auto;
  white-space: pre;
  font: clamp(12px, 1.08vw, 14px)/1.55 var(--vp-font-family-mono, monospace);
}

.terminal .summary {
  margin-top: 1.55em;
}

.terminal span {
  color: #58e68a;
}

.vp-hero .name::before {
  content: "";
  display: inline-block;
  width: 0.9em;
  height: 0.9em;
  margin-inline-end: 0.2em;
  background: url("../../../logo/logo.svg") center / contain no-repeat;
  vertical-align: -0.12em;
}
</style>
