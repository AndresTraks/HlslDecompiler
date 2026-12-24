cbuffer C : register(b0)
{
	uint index;
	uint shadowIndex;
};

SamplerState s;
Texture2D albedo;
Texture2D textures[] : register(t0, space1);
Texture2D<float> shadows[] : register(t0, space2);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	float4 r2;
	r0.x = index;
	r0 = asint(textures[r0.x].Sample(s, texcoord.xy));
	r1 = asint(albedo.Sample(s, texcoord.xy));
	r2.xy = texcoord.xy * float2(0.5, 0.5);
	r2 = textures[3].Sample(s, r2.xy);
	r0 = asint(asfloat(r0) * asfloat(r1) + r2);
	r1.x = shadowIndex;
	r1.x = asint(shadows[r1.x].Sample(s, texcoord.xy).x);
	o = asfloat(r0) * asfloat(r1.x);

	return o;
}
