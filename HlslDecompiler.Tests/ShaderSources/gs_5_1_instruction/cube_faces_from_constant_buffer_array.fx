struct Face
{
	float4x4 viewProj;
};

ConstantBuffer<Face> faces[6] : register(b0, space1);

struct GS_IN
{
	float4 position : POSITION;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(18)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	int4 r0;
	float2 r1;
	r0.x = 0;
	while (true) {
		r0.y = ((uint)r0.x >= 6) ? -1 : 0;
		if (r0.y != 0) break;
		r0.y = 0;
		while (true) {
			r0.z = ((uint)r0.y >= 3) ? -1 : 0;
			if (r0.z != 0) break;
			r0.z = asint(dot(i[r0.y].position, transpose(faces[r0.x].viewProj)[0]));
			r0.w = asint(dot(i[r0.y].position, transpose(faces[r0.x].viewProj)[1]));
			r1.x = dot(i[r0.y].position, transpose(faces[r0.x].viewProj)[2]);
			r1.y = dot(i[r0.y].position, transpose(faces[r0.x].viewProj)[3]);
			o.sv_position.x = asfloat(r0.z);
			o.sv_position.y = asfloat(r0.w);
			o.sv_position.z = r1.x;
			o.sv_position.w = r1.y;
			o.sv_rendertargetarrayindex = r0.x;
			stream.Append(o);
			r0.y = r0.y + 1;
		}
		stream.RestartStrip();
		r0.x = r0.x + 1;
	}
}
