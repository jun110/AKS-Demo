# Build stage
FROM node:18-alpine AS build
WORKDIR /app

# Copy package files
COPY package*.json ./
RUN npm ci --only=production

# Copy source code
COPY . .

# Set build-time environment variable for API URL
ARG REACT_APP_API_URL=http://localhost:5001/api
ENV REACT_APP_API_URL=$REACT_APP_API_URL

# Set build-time environment variable for Application Insights
ARG REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING
ENV REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING=$REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING

# Build the application
RUN npm run build

# Production stage
FROM nginx:alpine AS runtime
WORKDIR /usr/share/nginx/html

# Remove default nginx static assets
RUN rm -rf ./*

# Copy built application
COPY --from=build /app/build .

# Copy nginx configuration
COPY nginx.conf /etc/nginx/nginx.conf

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:3000/ || exit 1

# Expose port
EXPOSE 3000

# Start nginx as root (required for nginx)
CMD ["nginx", "-g", "daemon off;"]
