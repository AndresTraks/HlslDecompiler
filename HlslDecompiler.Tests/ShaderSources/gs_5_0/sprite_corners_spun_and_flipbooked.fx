cbuffer cb : register(b0)
{
	float4x4 proj;
	float2 frames;
	float lifetime;
};

struct GS_IN
{
	float3 position : POSITION;
	float age : AGE;
	float spin : SPIN;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	float t0 = saturate(i[0].age / lifetime);
	if (t0 >= 1) return;
	float t1 = 0.899999976 * t0 + 0.100000001;
	float t2 = floor(t0 * frames.x * frames.y);
	float t3 = t2 / frames.x;
	t0 = 1 - t0;
	float2 t4 = float2(fmod(t2, frames.x), floor(t3)) / frames;
	float t5 = sin(i[0].age * i[0].spin);
	float t6 = cos(i[0].age * i[0].spin);
	float2 t7 = float2(-t5 - t6, t6 - t5);
	o.sv_position = mul(float4(t1 * t7 + i[0].position.xy, i[0].position.z, 1), proj);
	o.texcoord = t4;
	o.texcoord1 = t0;
	stream.Append(o);
	float4 t8 = float4(1, 0, 0, 1) / frames.xyxy;
	float t9 = t4.x + t8.z;
	float t10 = t4.y + t8.w;
	float t11 = t5 + t6;
	o.sv_position = mul(float4(float2(t7.y, t11) * t1 + i[0].position.xy, i[0].position.z, 1), proj);
	o.texcoord = t4 + t8.xy;
	o.texcoord1 = t0;
	stream.Append(o);
	float t12 = t5 - t6;
	o.sv_position = mul(float4(float2(t12, t7.x) * t1 + i[0].position.xy, i[0].position.z, 1), proj);
	o.texcoord = float2(t9, t10);
	o.texcoord1 = t0;
	stream.Append(o);
	o.sv_position = mul(float4(float2(t11, t12) * t1 + i[0].position.xy, i[0].position.z, 1), proj);
	o.texcoord = t4 + 1 / frames;
	o.texcoord1 = t0;
	stream.Append(o);
}
