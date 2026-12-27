import { Link } from "react-router";
import { FiGrid } from "react-icons/fi";
import { GiTrousers, GiHoodie } from "react-icons/gi";

import { useCategories } from "../hooks/useCategories";

const categoryImages: Record<string, string> = {
	áo: "man-fashion.png",
	"váy liền": "woman-fashion.png",
	"giày nam": "man-shoe.png",
	"giày nữ": "woman-shoe.png",
	"túi xách": "woman-bag.png",
	"phụ kiện thời trang": "woman-jewelry.png",
	"đồng hồ": "watch.png",
};

const groupImages: Record<string, string> = {
	Top: "man-fashion.png",
	Dress: "woman-fashion.png",
	Footwear: "man-shoe.png",
	Bag: "woman-bag.png",
	Accessory: "woman-jewelry.png",
};

export const CategoryList = () => {
	const { data: categories = [], isPending, isError } = useCategories();

	return (
		<section className="main-category">
			<h3 className="section-title">Danh mục</h3>

			{isPending && <p>Đang tải danh mục...</p>}

			{isError && <p>Không thể tải danh mục.</p>}

			<div className="category-grid">
				{categories.map((category) => {
					const categoryName = category.name?.trim().toLowerCase() ?? "";

					const group = category.mixMatchGroup ?? "Unspecified";

					const image = categoryImages[categoryName] ?? groupImages[group];

					return (
						<Link
							key={category.id}
							to={`/products?categoryId=${category.id}`}
							className="category-item"
						>
							{image ? (
								<img
									src={`/images/main-category/${image}`}
									alt={category.name}
									className="category-image"
								/>
							) : (
								<div className="category-image-placeholder">
									{group === "Bottom" ? (
										<GiTrousers size={48} />
									) : group === "Outerwear" ? (
										<GiHoodie size={48} />
									) : (
										<FiGrid size={36} />
									)}
								</div>
							)}

							<span>{category.name}</span>
						</Link>
					);
				})}
			</div>
		</section>
	);
};
