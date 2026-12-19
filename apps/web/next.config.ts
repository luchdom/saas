import type { NextConfig } from "next";

const formerDashboardPages = ["clients", "staff", "catalog", "members", "profile"];

const nextConfig: NextConfig = {
  output: "standalone",
  devIndicators: false,
  async redirects() {
    return [
      { source: "/dashboard", destination: "/sell", permanent: true },
      ...formerDashboardPages.map(page => ({
        source: `/dashboard/${page}`,
        destination: `/${page}`,
        permanent: true
      }))
    ];
  }
};

export default nextConfig;
