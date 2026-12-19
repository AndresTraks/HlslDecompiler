cbuffer Camera : register(b0)
{
	float4x4 viewProjection;
	float3 cameraRight;
	float spriteSize;
	float3 cameraUp;
	float fadeDistance;
};

struct GS_IN
{
	float3 position : POSITION;
	float texcoord : TEXCOORD;
	float4 color : COLOR;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	if (i[0].texcoord <= 0) return;
	float t0 = saturate(i[0].texcoord) * spriteSize;
	float t1 = i[0].color.w * saturate(i[0].texcoord / fadeDistance);
	for (int t2 = 0; t2 < 4; t2 = t2 + 1) {
		float2 t3 = 2 * float2((float)(t2 & 1), (float)(t2 >> 1)) - 1;
		float3 t4 = t0 * (t3.x * cameraRight + t3.y * cameraUp) + i[0].position;
		o.sv_position = mul(float4(t4, 1), viewProjection);
		o.texcoord = 0.5 * t3 + 0.5;
		o.color = float4(i[0].color.xyz, t1);
		stream.Append(o);
	}
	stream.RestartStrip();
}
