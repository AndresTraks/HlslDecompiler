struct Light
{
	float3 direction;
	float intensity;
};

struct Material
{
	float4 color;
	float roughness;
	float metal;
};

cbuffer Frame : register(b0)
{
	uint pick;
};

cbuffer sun : register(b1)
{
	Light sun;
};

ConstantBuffer<Material> materials[4] : register(b0, space1);

struct PS_IN
{
	float3 normal : NORMAL;
	nointerpolation uint material : MATERIAL;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = saturate(dot(i.normal, sun.direction)) * sun.intensity;
	return t0 * materials[pick].color + materials[NonUniformResourceIndex(i.material)].roughness + materials[2].metal;
}
