float4 offsets[8] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = offsets[1].xy + texcoord.xy;
	r0 = tex2D(tex, r0.xy);
	r0 = r0 * offsets[1].z;
	r1.xy = offsets[0].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[0].z + r0;
	r1.xy = offsets[2].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[2].z + r0;
	r1.xy = offsets[3].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[3].z + r0;
	r1.xy = offsets[4].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[4].z + r0;
	r1.xy = offsets[5].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[5].z + r0;
	r1.xy = offsets[6].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	r0 = r1 * offsets[6].z + r0;
	r1.xy = offsets[7].xy + texcoord.xy;
	r1 = tex2D(tex, r1.xy);
	o = r1 * offsets[7].z + r0;

	return o;
}
