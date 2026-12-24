float4 cutoff;

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	int4 r0;
	float r1;
	r0 = asint(tex.Sample(s, texcoord.xy));
	r1 = asfloat(r0.w) + -(cutoff.x);
	o = asfloat(r0) * cutoff.y;
	r0.x = (r1.x < 0) ? -1 : 0;
	if (r0.x != 0) discard;

	return o;
}
