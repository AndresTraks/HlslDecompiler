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
	float4 o;

	int4 r0;
	r0.x = asint(saturate(dot(i.normal.xyz, sun.direction.xyz)));
	r0.x = asint(asfloat(r0.x) * sun.intensity);
	r0.y = pick;
	r0.z = i.material;
	r0 = asint(materials[r0.y].color * asfloat(r0.x) + materials[NonUniformResourceIndex(r0.z)].roughness);
	o = asfloat(r0) + materials[2].metal;

	return o;
}
