import { Outlet } from "react-router";
import { Header } from "../shared/components/header/Header";

import "../styles/header.css";
import { Footer } from "../shared/components/footer/Footer";

export const MainLayout = () => {
	return (
		<div className="main-layout">
			<Header />

			<main className="main-content">
				<Outlet />
			</main>

			<Footer />
		</div>
	);
};
