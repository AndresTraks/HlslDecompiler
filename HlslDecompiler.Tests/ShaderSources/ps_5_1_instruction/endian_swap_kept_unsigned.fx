cbuffer Fetch : register(b1, space1)
{
	uint slot;
	uint endian;
};

Texture2D<uint4> fetches[16] : register(t0, space2);

uint4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint4 o;

	int4 r0;
	int4 r1;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r1.x = slot;
	r0 = fetches[r1.x].Load(r0.xyz);
	r1.xy = (endian == int2(1, 2)) ? -1 : 0;
	if (r1.x != 0) {
		r1.z = r0.x << 8;
		r1.w = (uint)r0.x >> 8;
		r1.zw = r1.zw & int2(-16711936, 16711935);
		r0.x = r1.w + r1.z;
	}
	if (r1.y != 0) {
		r1.z = (uint)r0.x >> 16;
		o.x = (r1.z & ~(65535 << 16)) | ((r0.x << 16) & (65535 << 16));
	} else {
		o.x = r0.x;
	}
	if (r1.x != 0) {
		r0.x = r0.y << 8;
		r0.x = r0.x & -16711936;
		r1.z = (uint)r0.y >> 8;
		r1.z = r1.z & 16711935;
		r0.y = r0.x + r1.z;
	}
	if (r1.y != 0) {
		r0.x = (uint)r0.y >> 16;
		o.y = (r0.x & ~(65535 << 16)) | ((r0.y << 16) & (65535 << 16));
	} else {
		o.y = r0.y;
	}
	if (r1.x != 0) {
		r0.x = r0.z << 8;
		r0.y = (uint)r0.z >> 8;
		r0.xy = r0.xy & int2(-16711936, 16711935);
		r0.z = r0.y + r0.x;
	}
	if (r1.y != 0) {
		r0.x = (uint)r0.z >> 16;
		o.z = (r0.x & ~(65535 << 16)) | ((r0.z << 16) & (65535 << 16));
	} else {
		o.z = r0.z;
	}
	if (r1.x != 0) {
		r0.x = r0.w << 8;
		r0.y = (uint)r0.w >> 8;
		r0.xy = r0.xy & int2(-16711936, 16711935);
		r0.w = r0.y + r0.x;
	}
	if (r1.y != 0) {
		r0.x = (uint)r0.w >> 16;
		o.w = (r0.x & ~(65535 << 16)) | ((r0.w << 16) & (65535 << 16));
	} else {
		o.w = r0.w;
	}

	return o;
}
