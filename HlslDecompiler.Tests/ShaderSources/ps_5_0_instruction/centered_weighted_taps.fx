cbuffer C : register(b0)
{
	float2 texel;
	float4 weights[7];
};

SamplerState s;
Texture2D scene;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xz = texel.xx * float2(-3, -2);
	r0.yw = float2(0, 0);
	r0 = r0 + texcoord.xyxy;
	r1 = scene.Sample(s, r0.zw);
	r0 = scene.Sample(s, r0.xy);
	r1 = r1 * weights[1].x;
	r0 = r0 * weights[0].x + r1;
	r1.x = -(texel.x);
	r1.yw = float2(0, 0);
	r1.xy = r1.xy + texcoord.xy;
	r2 = scene.Sample(s, r1.xy);
	r0 = r2 * weights[2].x + r0;
	r2 = scene.Sample(s, texcoord.xy);
	r0 = r2 * weights[3].x + r0;
	r1.z = texel.x;
	r1.xy = r1.zw + texcoord.xy;
	r1 = scene.Sample(s, r1.xy);
	r0 = r1 * weights[4].x + r0;
	r1.xz = texel.xx * float2(2, 3);
	r1.yw = float2(0, 0);
	r1 = r1 + texcoord.xyxy;
	r2 = scene.Sample(s, r1.xy);
	r1 = scene.Sample(s, r1.zw);
	r0 = r2 * weights[5].x + r0;
	o = r1 * weights[6].x + r0;

	return o;
}
