# Imagen del front. No contiene claves ni contraseñas: la dirección de la API llega por API_URL al arrancar.

FROM node:24-slim AS build
WORKDIR /app

# Primero solo las dependencias: quedan en caché mientras no cambien
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY . .
RUN npm run build:node

FROM node:24-slim
WORKDIR /app
COPY --from=build /app/.output ./.output
ENV NODE_ENV=production \
    PORT=3000
EXPOSE 3000
USER node
CMD ["node", ".output/server/index.mjs"]
