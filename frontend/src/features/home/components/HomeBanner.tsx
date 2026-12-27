import { Link } from "react-router";

export const HomeBanner = () => {
	return (
		<div className="home-banner">
			<div className="main-banner">
				<Link to="/products" className="main-banner__items-link">
					<img
						src="/images/main-banner/banner-0.png"
						alt="Main banner"
						className="main-banner__items-img"
					/>
				</Link>
			</div>

			<div className="right-banner-wrapper">
				<div className="sub-banner">
					<Link to="/products" className="sub-banner__link">
						<img
							src="/images/right-side-banner/banner-1.png"
							alt="Right banner 1"
							className="sub-banner__img"
						/>
					</Link>
				</div>

				<div className="sub-banner">
					<Link to="/products" className="sub-banner__link">
						<img
							src="/images/right-side-banner/banner-2.png"
							alt="Right banner 2"
							className="sub-banner__img"
						/>
					</Link>
				</div>
			</div>
		</div>
	);
};
