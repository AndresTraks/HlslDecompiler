cbuffer C : register(b0)
{
	float2 texel;
	float4 kernel[3];
};

SamplerState s;
Texture2D scene;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = texcoord.xy + -(texel.xy);
	r0 = scene.Sample(s, r0.xy);
	r1 = texel.xyxy * float4(0, -1, 1, -1) + texcoord.xyxy;
	r2 = scene.Sample(s, r1.xy);
	r1 = scene.Sample(s, r1.zw);
	r2 = r2 * kernel[0].y;
	r0 = r0 * kernel[0].x + r2;
	r0 = r1 * kernel[0].z + r0;
	r1 = texel.xyxy * float4(-1, 0, 1, 0) + texcoord.xyxy;
	r2 = scene.Sample(s, r1.xy);
	r1 = scene.Sample(s, r1.zw);
	r0 = r2 * kernel[1].x + r0;
	r2 = scene.Sample(s, texcoord.xy);
	r0 = r2 * kernel[1].y + r0;
	r0 = r1 * kernel[1].z + r0;
	r1 = texel.xyxy * float4(-1, 1, 0, 1) + texcoord.xyxy;
	r2 = scene.Sample(s, r1.xy);
	r1 = scene.Sample(s, r1.zw);
	r0 = r2 * kernel[2].x + r0;
	r0 = r1 * kernel[2].y + r0;
	r1.xy = texcoord.xy + texel.xy;
	r1 = scene.Sample(s, r1.xy);
	o = r1 * kernel[2].z + r0;

	return o;
}
