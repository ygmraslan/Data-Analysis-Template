# Sürümler sabit: ":latest" etiketleri yeni major sürüm çıkınca kendiliğinden
# değişir ve build/çalışma bozulabilir. Pipeline'daki "build --pull" ile her
# deploy'da aynı major sürümün en güncel güvenlik yamaları yine çekilir.

# ---- Build Stage ----
# Node 22 LTS (Vite 7 için Node 20.19+ / 22.12+ gerekir)
FROM node:22-bookworm-slim AS build

WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# API istekleri nginx reverse proxy uzerinden gidecek
# /api path'i nginx tarafindan backend'e yonlendirilecek
ENV VITE_API_URL=/api

RUN npm run build

# ---- Production Stage ----
# Root olmayan kullanıcıyla 8080'de çalışan resmi nginx imajı (stable kanal)
FROM nginxinc/nginx-unprivileged:stable-alpine AS final

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf

EXPOSE 8080
