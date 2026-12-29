uint layerCount;

SamplerState s;
Texture2DArray layers;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	uint sv_coverage : SV_Coverage;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	r0.xy = asint(i.texcoord.xy);
	r1 = int4(0, 0, 0, 0);
	r0.w = 0;
	while (true) {
		r2.x = ((uint)r0.w >= layerCount) ? -1 : 0;
		if (r2.x != 0) break;
		r0.z = asint((float)(uint)r0.w);
		r2 = asint(layers.SampleLevel(s, asfloat(r0.xyz), 0));
		r0.z = (asfloat(r2.w) == 0) ? -1 : 0;
		if (r0.z != 0) {
			r0.z = r0.w + 1;
			r0.w = r0.z;
			continue;
		}
		r0.z = asint(-(asfloat(r1.w)) + 1);
		r2 = asint(asfloat(r2) * asfloat(r0.z) + asfloat(r1));
		r0.z = (0.990000010 < asfloat(r2.w)) ? -1 : 0;
		if (r0.z != 0) {
			r1 = r2;
			break;
		}
		r1 = r2;
		r0.w = r0.w + 1;
	}
	r0.x = (asfloat(r1.w) < 0.00999999978) ? -1 : 0;
	r0.y = (i.sv_coverage.x == 0) ? -1 : 0;
	r0.x = r0.y | r0.x;
	if (r0.x != 0) discard;
	o = asfloat(r1);

	return o;
}
