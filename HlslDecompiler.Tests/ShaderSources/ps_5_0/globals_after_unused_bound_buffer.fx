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
	return color * tint * exposure;
}
