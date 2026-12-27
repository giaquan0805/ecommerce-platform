import { Container } from "react-bootstrap";
import { HomeBanner } from "../components/HomeBanner";
import { HomeShortcuts } from "../components/HomeShortcuts";
import { CategoryList } from "../../categories/components/CategoryList";
import { ProductList } from "../../products/components/ProductList";

import "../../../styles/home.css";
import "../../../styles/catalog.css";

export const HomePage = () => {
	return (
		<div className="home-page">
			<Container>
				<HomeBanner />

				<HomeShortcuts />

				<div className="home-welcome-banner">
					<img
						src="/images/welcome-banner.png"
						alt="Ưu đãi dành cho khách hàng mới"
						className="home-welcome-banner__image"
					/>
				</div>

				<CategoryList />

				<ProductList />
			</Container>
		</div>
	);
};
