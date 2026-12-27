import { Container, Alert, Spinner } from "react-bootstrap";
import { Link, useParams, useSearchParams } from "react-router";
import { useQuery } from "@tanstack/react-query";

import { BsShop, BsBoxSeam, BsCalendar3, BsTruck } from "react-icons/bs";

import { getShopById } from "../api/publicShopApi";
import { ProductList } from "../../products/components/ProductList";
import { formatCurrency } from "../../../shared/utils/formatCurrency";

import "../../../styles/shop-detail.css";

export const ShopDetailPage = () => {
	const { id } = useParams();
	const [searchParams, setSearchParams] = useSearchParams();

	const isValidId = Boolean(id && /^[1-9]\d*$/.test(id));

	const requestedPage = Number(searchParams.get("page") ?? 1);

	const page =
		Number.isSafeInteger(requestedPage) && requestedPage > 0
			? requestedPage
			: 1;

	const {
		data: shop,
		isPending,
		isError,
	} = useQuery({
		queryKey: ["shop-detail", id],
		queryFn: () => getShopById(id!),
		enabled: isValidId,
	});

	const handlePageChange = (newPage: number) => {
		const params = new URLSearchParams(searchParams);

		params.set("page", String(newPage));

		setSearchParams(params);
	};

	if (!isValidId) {
		return (
			<Container className="py-4">
				<Alert variant="warning">Cửa hàng không hợp lệ.</Alert>
			</Container>
		);
	}

	if (isPending) {
		return (
			<Container className="py-5 text-center">
				<Spinner animation="border" />
				<p className="mt-3">Đang tải cửa hàng...</p>
			</Container>
		);
	}

	if (isError || !shop) {
		return (
			<Container className="py-4">
				<Alert variant="warning">Không thể tải thông tin cửa hàng.</Alert>

				<Link to="/products">Tiếp tục mua sắm</Link>
			</Container>
		);
	}

	return (
		<Container className="py-4">
			{/* Đường dẫn điều hướng */}

			<nav className="product-breadcrumb" aria-label="Đường dẫn điều hướng">
				<Link to="/">Trang chủ</Link>
				<span>›</span>
				<span>Cửa hàng</span>
				<span>›</span>
				<span>{shop.name}</span>
			</nav>

			{/* Thông tin cửa hàng */}

			<section className="public-shop">
				<div className="public-shop__banner">
					{shop.bannerUrl && (
						<img src={shop.bannerUrl} alt={`Banner ${shop.name}`} />
					)}

					<div className="public-shop__identity">
						<div className="public-shop__logo">
							{shop.logoUrl ? (
								<img src={shop.logoUrl} alt={shop.name} />
							) : (
								<BsShop size={36} />
							)}
						</div>

						<div>
							<h1>{shop.name}</h1>
							<span>{shop.productCount ?? 0} sản phẩm</span>
						</div>
					</div>
				</div>

				{/* Thông tin thống kê */}

				<div className="public-shop__info">
					<div className="public-shop__stat">
						<BsBoxSeam size={20} />

						<div>
							<small>Sản phẩm</small>
							<strong>{shop.productCount ?? 0}</strong>
						</div>
					</div>

					<div className="public-shop__stat">
						<BsCalendar3 size={20} />

						<div>
							<small>Tham gia</small>

							<strong>
								{shop.createdAt
									? new Date(shop.createdAt).toLocaleDateString("vi-VN")
									: "Chưa cập nhật"}
							</strong>
						</div>
					</div>

					<div className="public-shop__stat">
						<BsTruck size={22} />

						<div>
							<small>Phí vận chuyển mặc định</small>

							<strong>{formatCurrency(shop.defaultShippingFee ?? 0)}</strong>
						</div>
					</div>
				</div>

				{shop.description && (
					<div className="public-shop__description">
						<h5>Giới thiệu cửa hàng</h5>
						<p>{shop.description}</p>
					</div>
				)}
			</section>

			{/* Danh sách sản phẩm của shop */}

			<div className="public-shop__products">
				<ProductList
					key={id}
					params={{
						ShopId: id,
						Page: page,
						PageSize: 12,
					}}
					onPageChange={handlePageChange}
				/>
			</div>
		</Container>
	);
};
