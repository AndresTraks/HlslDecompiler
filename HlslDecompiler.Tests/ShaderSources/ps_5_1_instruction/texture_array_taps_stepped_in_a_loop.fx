SamplerState s;
Texture2D t[6];

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = t[0].Sample(s, texcoord.xy);
	r1 = texcoord.xyxy + float4(0.00999999978, 0.00999999978, 0.0199999996, 0.0199999996);
	r2 = t[1].Sample(s, r1.xy);
	r0 = r0 + r2;
	r1 = t[2].Sample(s, r1.zw);
	r0 = r0 + r1;
	r1 = texcoord.xyxy + float4(0.0299999993, 0.0299999993, 0.0399999991, 0.0399999991);
	r2 = t[3].Sample(s, r1.xy);
	r0 = r0 + r2;
	r1 = t[4].Sample(s, r1.zw);
	r0 = r0 + r1;
	r1.xy = texcoord.xy + float2(0.0499999970, 0.0499999970);
	r1 = t[5].Sample(s, r1.xy);
	r0 = r0 + r1;
	o = r0 * float4(0.166666672, 0.166666672, 0.166666672, 0.166666672);

	return o;
}
