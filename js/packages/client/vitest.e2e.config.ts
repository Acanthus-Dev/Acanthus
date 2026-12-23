import { defineConfig } from "vitest/config";

// End-to-end run against the .NET sample API: needs the .NET SDK (the test builds the sample if necessary).
export default defineConfig({
  // One file at a time: each one builds the sample, and two builds at once fail on a clean checkout.
  test: { include: ["test/e2e/**/*.test.ts"], fileParallelism: false, testTimeout: 60_000, hookTimeout: 300_000 },
});
