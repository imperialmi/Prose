FROM nginx:alpine AS base
WORKDIR /usr/share/nginx/html
EXPOSE 80

FROM node:26-alpine AS build
WORKDIR /src

RUN npm install -g pnpm@12

COPY ["prose-web/package.json", "prose-web/"]
COPY ["prose-web/pnpm-lock.yaml", "prose-web/"]
RUN pnpm install --dir prose-web --frozen-lockfile

COPY . .
WORKDIR /src/prose-web
RUN pnpm build

FROM base AS final
COPY ["prose-web/nginx.conf", "/etc/nginx/conf.d/default.conf"]
COPY --from=build ["/src/prose-web/dist", "."]