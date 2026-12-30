float2 texel;
float weights[4];

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = texel.xyxy * float4(0, -3, 0, -1) + i.texcoord.xyxy;
	r1 = src.Sample(s, r0.zw);
	r0 = src.Sample(s, r0.xy);
	r1 = r1 * weights[1];
	r0 = r0 * weights[0] + r1;
	r1 = texel.xyxy * float4(0, 1, 0, 3) + i.texcoord.xyxy;
	r2 = src.Sample(s, r1.xy);
	r1 = src.Sample(s, r1.zw);
	r0 = r2 * weights[2] + r0;
	o = r1 * weights[3] + r0;

	return o;
}
