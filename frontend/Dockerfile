FROM nginx:alpine

COPY frontend/index.html /usr/share/nginx/html/index.html
COPY frontend/nginx.conf /etc/nginx/templates/default.conf.template

ENV BACKEND_SERVICE=chatapp-api

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
