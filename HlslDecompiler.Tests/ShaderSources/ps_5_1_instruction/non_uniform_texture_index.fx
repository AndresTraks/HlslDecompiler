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
	float4 o;

	int4 r0;
	int4 r1;
	r0.x = albedoIndex;
	r0 = asint(textures[r0.x].Sample(linearWrap, i.texcoord.xy));
	r1.xy = asint(i.texcoord.xy + i.texcoord.xy);
	r1.z = i.instance;
	r1 = asint(textures[NonUniformResourceIndex(r1.z)].Sample(linearWrap, asfloat(r1.xy)));
	o = asfloat(r0) * asfloat(r1);

	return o;
}
