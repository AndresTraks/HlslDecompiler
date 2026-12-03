struct GS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(3)]
void main(InputPatch<GS_IN, 3> i, inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	int3 r0;
	r0.x = 0;
	while (true) {
		r0.y = (r0.x >= 3) ? -1 : 0;
		if (r0.y != 0) break;
		r0.yz = asint(float2(0.5, 0.5) * i[r0.x].texcoord.xy);
		o.sv_position.xyz = i[r0.x].position.xyz;
		o.sv_position.w = 1;
		o.texcoord = asfloat(r0.yz);
		stream.Append(o);
		r0.x = r0.x + 1;
	}
}
