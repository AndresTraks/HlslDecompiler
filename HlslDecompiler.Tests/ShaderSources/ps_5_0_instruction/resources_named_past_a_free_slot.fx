SamplerState s;
SamplerState p : register(s2);
SamplerState q : register(s3);
Texture2D<float> a;
Texture2D b : register(t2);
Texture2D<float> c : register(t5);
Texture2D<float> d : register(t6);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.x = a.Sample(s, texcoord.xy).x;
	r1 = b.Sample(p, texcoord.xy);
	r0.y = c.Sample(q, texcoord.xy).x;
	r0 = r0.x * r1 + r0.y;
	r1.xy = texcoord.xy + texcoord.xy;
	r1.x = d.Sample(s, r1.xy).x;
	o = r0 + -(r1.x);

	return o;
}
