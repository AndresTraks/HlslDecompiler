cbuffer Reserved0 : register(b0)
{
	float4 reserved0;
};

float exposure;

cbuffer PerFrame : register(b2)
{
	float4 tint;
};

float4 main(float4 color : COLOR) : SV_Target
{
	float4 o;

	float4 r0;
	r0 = color * tint;
	o = r0 * exposure;

	return o;
}
