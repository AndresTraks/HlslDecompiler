Texture2D<uint> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	r0.xy = f32tof16(sv_position.xy);
	r0.z = (uint)r0.y & 65535;
	r0.x = r0.y * 65536 + r0.x;
	r0.xy = asint(f16tof32(r0.xz));
	o.z = asfloat(r0.x) + asfloat(r0.y);
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r0.x = ids.Load(r0.xyz).x;
	r0.y = (uint)r0.x != 0 ? 31 - firstbithigh((uint)r0.x) : -1;
	r0.y = -(r0.y) + 31;
	r0.y = asint((float)(uint)r0.y);
	r0.y = asint(asfloat(r0.y) * 0.03125);
	o.w = (r0.x != 0) ? asfloat(r0.y) : 134217728;
	r0.y = countbits(r0.x);
	r0.x = reversebits(r0.x);
	r0.x = asint((float)(uint)r0.x);
	o.y = asfloat(r0.x) * 0.000000000232830644;
	r0.x = asint((float)(uint)r0.y);
	o.x = asfloat(r0.x) * 0.03125;

	return o;
}
