FROM node:22-alpine AS build

WORKDIR /app

COPY src/admosa-web/package*.json ./
RUN npm ci

COPY src/admosa-web/ ./
RUN npm run build

FROM nginx:alpine AS final

COPY src/admosa-web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 10000

CMD ["nginx", "-g", "daemon off;"]
