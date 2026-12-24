cbuffer Material : register(b0)
{
	uint albedoIndex;
};

SamplerState linearWrap;
Texture2D textures[64] : register(t0, space1);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	nointerpolation uint instance : INSTANCE;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = textures[NonUniformResourceIndex(i.instance)].Sample(linearWrap, 2 * i.texcoord);
	float4 t1 = textures[albedoIndex].Sample(linearWrap, i.texcoord);
	return t0 * t1;
}
