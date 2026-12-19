cbuffer C : register(b0)
{
	float2 texel;
	float blend;
};

SamplerState lin;
Texture2D cur;
Texture2D hist;
Texture2D<float2> vel;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	int3 t0 = int3((int2)i.sv_position.xy, 0);
	float3 t1 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(1, 1, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, 1, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, 1, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t2 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(0, 1, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(0, 1, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(0, 1, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t3 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(-1, 1, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(-1, 1, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(-1, 1, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t4 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(1, 0, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, 0, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, 0, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t5 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(1, -1, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, -1, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(1, -1, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t6 = float3(dot(cur.Load(int3(t0.xy, 0) + int3(-1, 0, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(-1, 0, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.xy, 0) + int3(-1, 0, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t7 = float3(dot(cur.Load(t0).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(t0).xz, float2(0.5, -0.5)), dot(cur.Load(t0).xzy, float3(-0.25, -0.25, 0.5)));
	float2 t8 = i.texcoord - vel.Load(t0).xy;
	float t9 = any(abs(t8 - 0.5) > 0.5) ? 1 : blend;
	int3 t10 = int3(t0.xy - 1, 0);
	float3 t11 = float3(dot(cur.Load(t10).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(t10).xz, float2(0.5, -0.5)), dot(cur.Load(t10).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t12 = float3(dot(cur.Load(int3(t0.x, t10.y, 0)).xzy, float3(0.25, 0.25, 0.5)), dot(cur.Load(int3(t0.x, t10.y, 0)).xz, float2(0.5, -0.5)), dot(cur.Load(int3(t0.x, t10.y, 0)).xzy, float3(-0.25, -0.25, 0.5)));
	float3 t13 = hist.SampleLevel(lin, t8, 0).xyz;
	float3 t14 = lerp(clamp(float3(dot(t13.xzy, float3(0.25, 0.25, 0.5)), dot(t13.xz, float2(0.5, -0.5)), dot(t13.xzy, float3(-0.25, -0.25, 0.5))), min(t1, min(t2, min(t3, min(t4, min(t7, min(t6, min(t5, min(t12, min(t11, 1000000000))))))))), max(t1, max(t2, max(t3, max(t4, max(t7, max(t6, max(t5, max(t12, max(t11, -1000000000)))))))))), t7, t9);
	return float4(t14.x + t14.y - t14.z, t14.x + t14.z, t14.x - t14.y - t14.z, 1);
}
