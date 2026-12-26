float4 offsets[8];
float4 weights[2];
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = offsets[1].xy + texcoord.xy;
	r0 = tex2D(s, r0.xy);
	r0 = r0 * weights[0].y;
	r1.xy = offsets[0].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[0].x + r0;
	r1.xy = offsets[2].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[0].z + r0;
	r1.xy = offsets[3].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[0].w + r0;
	r1.xy = offsets[4].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[1].x + r0;
	r1.xy = offsets[5].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[1].y + r0;
	r1.xy = offsets[6].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	r0 = r1 * weights[1].z + r0;
	r1.xy = offsets[7].xy + texcoord.xy;
	r1 = tex2D(s, r1.xy);
	o = r1 * weights[1].w + r0;

	return o;
}
