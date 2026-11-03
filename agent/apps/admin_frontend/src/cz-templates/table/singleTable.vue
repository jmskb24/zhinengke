<script setup>
import { ref, reactive, computed, watch, onMounted } from "vue";

const data = reactive({
  list: [
    {
      id: 1,
      date: "2016-05-03",
      name: "Tom",
      isMate: true,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 2,
      date: "2016-05-02",
      name: "Json",
      isMate: true,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 3,
      date: "2016-05-04",
      name: "Nana",
      isMate: false,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
    {
      id: 4,
      date: "2016-05-01",
      name: "Lucy",
      isMate: false,
      address: "No. 189, Grove St, Los Angeles",
      age: 20,
    },
  ],
  queryForm: {
    deviceId: number, //设备id
  },
});
const func = {
  handleSizeChange(val) {
    console.log(`每页 ${val} 条`);
  },
  handleCurrentChange(val) {
    console.log(`当前页: ${val}`);
  },
};
</script>
<template>
  <div class="table-block">
    <el-table
      :data="data.list"
      style="width: 100%"
      defult-sort="{prop: 'date', order: 'ascending'}"
      row-key="id"
      row-class-name="table-row-class"
      cell-class-name="table-cell-class"
      header-row-class-name="table-header-row-class"
      header-cell-class-name="table-header-cell-class">
      <el-table-column prop="date" label="Date" width="180" sortable />
      <el-table-column prop="name" label="Name" width="180" />
      <el-table-column
        prop="address"
        label="Address"
        min-width="180"
        show-overflow-tooltip />
    </el-table>
    <div class="pagination-block">
    <el-pagination
      :page-size="data.pagination.pageSize"
      layout="total, sizes, prev, pager, next, jumper"
      :total="data.list.length"
      @size-change="func.handleSizeChange"
      @current-change="func.handleCurrentChange" />
  </div>
  </div>
</template>
<style lang="scss" scoped>
.table-block {
  height: fit-content;
  width: 100%;
  background-color: #ffffff;
  padding: 15px;
  .handle-block {
    padding: 0px 0px 10px 0px;
  }
  //deep穿透
  :deep(.table-row-class) {
    height: 48px;
    font-size: 14px;
    color: #232427;
  }
  :deep(.table-cell-class) {
    text-align: left;
    color: #232427;
  }
  :deep(.table-header-row-class) {
    height: 50px;
    background-color: #fafafa;
    font-size: 14px;
    color: #232427;
  }
  :deep(.table-header-cell-class) {
    text-align: left;
    color: #232427;
  }
  .handle-col-title {
    font-size: 14px;
    text-align: center;
  }
  .handle-col-content {
    display: flex;
    gap: 10px;
    justify-content: center;
  }
  .pagination-block {
    width: 100%;
    margin-top: 10px;
    display: flex;
    justify-content: flex-end;
  }
  .pagination-block .demonstration {
    margin-bottom: 16px;
  }
  .pagination-block {
    width: 100%;
    margin-top: 10px;
    display: flex;
    justify-content: flex-end;
  }
  .pagination-block .demonstration {
    margin-bottom: 16px;
  }
}
</style>
