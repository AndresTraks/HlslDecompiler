SamplerState s;
Texture2D t[4];

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = t[0].Sample(s, texcoord.xy);
	r1 = t[1].Sample(s, texcoord.xy);
	r0 = r0 + r1;
	r1 = t[2].Sample(s, texcoord.xy);
	r0 = r0 + r1;
	r1 = t[3].Sample(s, texcoord.xy);
	o = r0 + r1;

	return o;
}
