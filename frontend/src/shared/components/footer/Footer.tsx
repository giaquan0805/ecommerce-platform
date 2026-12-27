import { Container, Row, Col } from "react-bootstrap";
import { Link } from "react-router";
import { FiShoppingBag, FiCamera, FiTruck } from "react-icons/fi";
import { BsStars } from "react-icons/bs";

import "../../../styles/footer.css";

export const Footer = () => {
	return (
		<footer className="fashion-footer">
			<Container>
				<Row className="g-4 fashion-footer__content">
					{/* Giới thiệu */}

					<Col sm={6} lg={3}>
						<Link to="/" className="fashion-footer__logo">
							<FiShoppingBag size={30} />
							FASHION AI
						</Link>

						<p className="fashion-footer__description">
							Sàn thương mại điện tử thời trang tích hợp công nghệ AI thử đồ và
							phối đồ thông minh.
						</p>
					</Col>

					{/* Hỗ trợ khách hàng */}

					<Col sm={6} lg={3}>
						<h6 className="fashion-footer__title">HỖ TRỢ KHÁCH HÀNG</h6>

						<ul className="fashion-footer__links">
							<li>
								<Link to="/products">Mua sắm</Link>
							</li>

							<li>
								<Link to="/orders">Theo dõi đơn hàng</Link>
							</li>

							<li>
								<Link to="/account/addresses">Địa chỉ nhận hàng</Link>
							</li>

							<li>
								<Link to="/account/profile">Tài khoản của tôi</Link>
							</li>
						</ul>
					</Col>

					{/* Khám phá */}

					<Col sm={6} lg={3}>
						<h6 className="fashion-footer__title">KHÁM PHÁ FASHION AI</h6>

						<ul className="fashion-footer__links">
							<li>
								<Link to="/">Trang chủ</Link>
							</li>

							<li>
								<Link to="/products">Sản phẩm thời trang</Link>
							</li>

							<li>
								<Link to="/account/try-on-history">Lịch sử thử đồ AI</Link>
							</li>

							<li>
								<Link to="/shops/apply">Trở thành người bán</Link>
							</li>
						</ul>
					</Col>

					{/* Tính năng nổi bật */}

					<Col sm={6} lg={3}>
						<h6 className="fashion-footer__title">TÍNH NĂNG NỔI BẬT</h6>

						<ul className="fashion-footer__features">
							<li>
								<FiCamera />
								AI Virtual Try-On
							</li>

							<li>
								<BsStars />
								AI Mix & Match
							</li>

							<li>
								<FiTruck />
								Thanh toán khi nhận hàng
							</li>
						</ul>
					</Col>
				</Row>
			</Container>

			{/* Copyright */}

			<div className="fashion-footer__bottom">
				<Container>
					<p className="mb-0">
						© {new Date().getFullYear()} FASHION AI. All rights reserved.
					</p>
				</Container>
			</div>
		</footer>
	);
};
