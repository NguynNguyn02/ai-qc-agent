# Image Playwright chính thức, version khớp package.json
FROM mcr.microsoft.com/playwright:v1.66.0-noble
WORKDIR /app
COPY apps/worker/package.json apps/worker/package-lock.json* ./
RUN npm ci --omit=dev || npm install --omit=dev
COPY apps/worker/tsconfig.json ./
COPY apps/worker/src ./src
COPY schemas /schemas
ENV ACTION_SCHEMA=/schemas/action.schema.json QC_ASSETS_DIR=/qc-assets
USER pwuser
CMD ["npx", "tsx", "src/main.ts"]
